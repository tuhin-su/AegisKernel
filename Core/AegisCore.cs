using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace AegisKernel.Core;

public class AegisCore
{
    private readonly ConcurrentDictionary<string, ConnectionContext> _connections = new();
    private readonly ConcurrentDictionary<string, string> _userToConnection = new();
    private readonly Dictionary<string, Type> _packages = new();
    private readonly Dictionary<string, BaseAdapter> _adapters = new();
    private readonly IConfiguration _configuration;
    private readonly ILogger<AegisCore> _logger;

    public AegisCore(IConfiguration configuration, ILogger<AegisCore> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task Initialize()
    {
        _logger.LogInformation("Initializing AegisCore...");
        await LoadPackages();
        await LoadAdapters();
        await LoadGuards();
        _logger.LogInformation("AegisCore initialized successfully");
    }

    #region Auto-Loading

    private Task LoadPackages()
    {
        var packageTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(BasePackage)));

        foreach (var type in packageTypes)
        {
            var packageName = type.Namespace?.Replace("AegisKernel.Packages.", "") + "." + type.Name;
            _packages[packageName] = type;
            _logger.LogInformation("Loaded package: {PackageName}", packageName);
        }

        return Task.CompletedTask;
    }

    private async Task LoadAdapters()
    {
        var adapterTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(BaseAdapter)));

        foreach (var type in adapterTypes)
        {
            var adapter = (BaseAdapter)Activator.CreateInstance(type)!;
            adapter.SetCore(this);
            await adapter.Initialize();
            _adapters[type.Name] = adapter;
            _logger.LogInformation("Loaded adapter: {AdapterName}", type.Name);
        }
    }

    private Task LoadGuards()
    {
        var guardTypes = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(BaseGuard)));

        foreach (var type in guardTypes)
        {
            _logger.LogInformation("Loaded guard: {GuardName}", type.Name);
        }

        return Task.CompletedTask;
    }

    #endregion

    #region Connection Management

    public void AddConnection(ConnectionContext context)
    {
        _connections[context.ConnectionId] = context;
        _logger.LogInformation("Connection added: {ConnectionId}", context.ConnectionId);
    }

    public void SetUserId(string connectionId, string userId)
    {
        if (_connections.TryGetValue(connectionId, out var context))
        {
            context.UserId = userId;
            _userToConnection[userId] = connectionId;
            _logger.LogInformation("User {UserId} mapped to connection {ConnectionId}", userId, connectionId);
        }
    }

    public void RemoveConnection(string connectionId)
    {
        if (_connections.TryRemove(connectionId, out var context))
        {
            if (context.UserId != null)
            {
                _userToConnection.TryRemove(context.UserId, out _);
            }
            _logger.LogInformation("Connection removed: {ConnectionId}", connectionId);
        }
    }

    public ConnectionContext? GetConnection(string connectionId)
    {
        _connections.TryGetValue(connectionId, out var context);
        return context;
    }

    public ConnectionContext? GetConnectionByUserId(string userId)
    {
        if (_userToConnection.TryGetValue(userId, out var connectionId))
        {
            return GetConnection(connectionId);
        }
        return null;
    }

    #endregion

    #region Messaging Functions

    public async Task Send(ConnectionContext context, object data)
    {
        if (context.WebSocket.State == WebSocketState.Open)
        {
            var json = JsonSerializer.Serialize(new { success = true, data });
            var bytes = Encoding.UTF8.GetBytes(json);
            await context.WebSocket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
        }
    }

    public async Task SendError(ConnectionContext context, string error)
    {
        if (context.WebSocket.State == WebSocketState.Open)
        {
            var json = JsonSerializer.Serialize(new { success = false, error });
            var bytes = Encoding.UTF8.GetBytes(json);
            await context.WebSocket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
        }
    }

    public async Task SendTo(string userId, object data)
    {
        var context = GetConnectionByUserId(userId);
        if (context != null)
        {
            await Send(context, data);
        }
    }

    public async Task SendGroup(string[] userIds, object data)
    {
        var tasks = userIds.Select(userId => SendTo(userId, data));
        await Task.WhenAll(tasks);
    }

    public async Task SendExemptGroup(string[] exemptUserIds, object data)
    {
        var exemptSet = new HashSet<string>(exemptUserIds);
        var tasks = _connections.Values
            .Where(c => c.UserId != null && !exemptSet.Contains(c.UserId))
            .Select(c => Send(c, data));
        await Task.WhenAll(tasks);
    }

    public async Task SendExemptMe(ConnectionContext currentContext, object data)
    {
        var tasks = _connections.Values
            .Where(c => c.ConnectionId != currentContext.ConnectionId)
            .Select(c => Send(c, data));
        await Task.WhenAll(tasks);
    }

    public async Task SendAll(object data)
    {
        var tasks = _connections.Values.Select(c => Send(c, data));
        await Task.WhenAll(tasks);
    }

    #endregion

    #region Configuration

    public T? Config<T>(string key)
    {
        return _configuration.GetValue<T>(key);
    }

    public string? Config(string key)
    {
        return _configuration[key];
    }

    #endregion

    #region Method Invocation

    public async Task<object?> InvokeMethod(ConnectionContext context, string exec, JsonElement[] args)
    {
        try
        {
            // Parse exec format: "pkg.class.function" or "Namespace.Class.Method"
            var parts = exec.Split('.');
            if (parts.Length < 3)
            {
                throw new Exception("Invalid exec format. Expected: Package.Class.Method");
            }

            // Find the package class
            var packageKey = string.Join(".", parts.Take(parts.Length - 1));
            if (!_packages.TryGetValue(packageKey, out var packageType))
            {
                throw new Exception($"Package not found: {packageKey}");
            }

            // Get the method
            var methodName = parts[^1];
            var method = packageType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
            if (method == null)
            {
                throw new Exception($"Method not found: {methodName} in {packageKey}");
            }

            // Validate guards
            var guards = method.GetCustomAttributes<BaseGuard>();
            foreach (var guard in guards)
            {
                var isValid = await guard.Execute(context, this);
                if (!isValid)
                {
                    throw new Exception(guard.ErrorMessage);
                }
            }

            // Create package instance and set context
            var package = (BasePackage)Activator.CreateInstance(packageType)!;
            package.SetContext(this, context);

            // Convert JSON arguments to method parameters
            var parameters = method.GetParameters();
            var convertedArgs = new object?[parameters.Length];

            for (int i = 0; i < parameters.Length && i < args.Length; i++)
            {
                var paramType = parameters[i].ParameterType;
                convertedArgs[i] = JsonSerializer.Deserialize(args[i].GetRawText(), paramType);
            }

            // Invoke the method
            var result = method.Invoke(package, convertedArgs);

            // Handle async methods
            if (result is Task task)
            {
                await task;
                var resultProperty = task.GetType().GetProperty("Result");
                return resultProperty?.GetValue(task);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invoking method: {Exec}", exec);
            throw;
        }
    }

    #endregion

    public T? GetAdapter<T>() where T : BaseAdapter
    {
        var adapter = _adapters.Values.FirstOrDefault(a => a is T);
        return adapter as T;
    }
}
