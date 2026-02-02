# Creating Adapters

Adapters provide reusable functionality like database access, email sending, caching, etc. They're initialized once and shared across all packages.

## Overview

- **Location:** `Adapters/` folder
- **Base Class:** `BaseAdapter`
- **Auto-loaded:** Yes (automatically discovered and initialized on server startup)
- **Namespace Pattern:** `AegisKernel.Adapters.{FolderName}`
- **Lifecycle:** Singleton per adapter type

## Quick Start

### 1. Create an Adapter File

Create a new C# file in the `Adapters/` folder. Organize by functionality.

**Example:** `Adapters/Mail/MailAdapter.cs`

```csharp
using AegisKernel.Core;

namespace AegisKernel.Adapters.Mail;

public class MailAdapter : BaseAdapter
{
    private SmtpClient? _smtpClient;

    public override async Task Initialize()
    {
        // Initialization logic here
        var host = Config<string>("Mail:SmtpHost");
        var port = Config<int>("Mail:SmtpPort");
        
        // Setup your service
        _smtpClient = new SmtpClient(host, port);
        
        await Task.CompletedTask;
    }

    public override async Task Dispose()
    {
        // Cleanup logic here
        _smtpClient?.Dispose();
        await Task.CompletedTask;
    }

    // Your public methods
    public async Task SendEmail(string to, string subject, string body)
    {
        // Implementation
    }
}
```

### 2. Use in Packages

```csharp
public class UserPackage : BasePackage
{
    public async Task<object> SendWelcomeEmail()
    {
        var mailer = Core.GetAdapter<MailAdapter>();
        if (mailer != null)
        {
            await mailer.SendEmail(
                "user@example.com",
                "Welcome!",
                "Thanks for joining!"
            );
        }
        return new { success = true };
    }
}
```

## Built-in Properties

### `Core` (AegisCore)

Access to the core system and its functionality.

```csharp
protected AegisCore Core { get; set; }
```

**Usage:**
```csharp
// Access configuration
var value = Core.Config<string>("SomeKey");

// Get another adapter
var otherAdapter = Core.GetAdapter<CacheAdapter>();

// Send messages (if you have a connection context)
// Note: Adapters don't have direct access to Context
```

## Built-in Methods

### `Config<T>(string key)`

Get a configuration value from `appsettings.json` with automatic type conversion.

```csharp
protected T? Config<T>(string key)
```

**Example:**
```csharp
public override async Task Initialize()
{
    // String configuration
    var host = Config<string>("Database:Host");
    
    // Integer configuration
    var port = Config<int>("Database:Port");
    
    // Boolean configuration
    var enableSsl = Config<bool>("Database:EnableSsl");
    
    // Nested configuration
    var connectionString = Config<string>("Database:ConnectionString");
    
    await Task.CompletedTask;
}
```

**Configuration format in `appsettings.json`:**
```json
{
  "Database": {
    "Host": "localhost",
    "Port": 5432,
    "EnableSsl": true,
    "ConnectionString": "Host=localhost;Database=mydb"
  }
}
```

---

### `Initialize()`

Called once when the server starts. Use for setup, connection creation, etc.

```csharp
public override async Task Initialize()
```

**Example:**
```csharp
public override async Task Initialize()
{
    var apiKey = Config<string>("ThirdParty:ApiKey");
    var baseUrl = Config<string>("ThirdParty:BaseUrl");
    
    _httpClient = new HttpClient
    {
        BaseAddress = new Uri(baseUrl)
    };
    _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
    
    Console.WriteLine($"ThirdPartyAdapter initialized with base URL: {baseUrl}");
    
    await Task.CompletedTask;
}
```

---

### `Dispose()`

Called when the server shuts down. Use for cleanup, closing connections, etc.

```csharp
public override async Task Dispose()
```

**Example:**
```csharp
public override async Task Dispose()
{
    if (_dbConnection != null)
    {
        await _dbConnection.CloseAsync();
        await _dbConnection.DisposeAsync();
    }
    
    _httpClient?.Dispose();
    
    Console.WriteLine("Adapter disposed successfully");
    
    await Task.CompletedTask;
}
```

---

### `SetCore(AegisCore core)`

Called automatically by the framework. Don't override this unless you know what you're doing.

```csharp
public void SetCore(AegisCore core)
```

## Example Adapters

### Database Adapter

**File:** `Adapters/Database/PgsqlAdapter.cs`

```csharp
using AegisKernel.Core;
using Npgsql;

namespace AegisKernel.Adapters.Database;

public class PgsqlAdapter : BaseAdapter
{
    private NpgsqlConnection? _connection;

    public override async Task Initialize()
    {
        var connectionString = Config<string>("Database:ConnectionString");
        
        if (!string.IsNullOrEmpty(connectionString))
        {
            _connection = new NpgsqlConnection(connectionString);
            await _connection.OpenAsync();
            Console.WriteLine("PostgreSQL connection established");
        }
    }

    public override async Task Dispose()
    {
        if (_connection != null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }
    }

    public async Task<T?> QuerySingle<T>(string sql, object? parameters = null)
    {
        if (_connection == null || _connection.State != System.Data.ConnectionState.Open)
        {
            throw new InvalidOperationException("Database connection is not available");
        }

        await using var cmd = new NpgsqlCommand(sql, _connection);
        
        if (parameters != null)
        {
            foreach (var prop in parameters.GetType().GetProperties())
            {
                cmd.Parameters.AddWithValue(prop.Name, prop.GetValue(parameters) ?? DBNull.Value);
            }
        }

        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return (T?)reader.GetValue(0);
        }

        return default;
    }

    public async Task<int> Execute(string sql, object? parameters = null)
    {
        if (_connection == null || _connection.State != System.Data.ConnectionState.Open)
        {
            throw new InvalidOperationException("Database connection is not available");
        }

        await using var cmd = new NpgsqlCommand(sql, _connection);
        
        if (parameters != null)
        {
            foreach (var prop in parameters.GetType().GetProperties())
            {
                cmd.Parameters.AddWithValue(prop.Name, prop.GetValue(parameters) ?? DBNull.Value);
            }
        }

        return await cmd.ExecuteNonQueryAsync();
    }
}
```

### Cache Adapter

**File:** `Adapters/Cache/RedisAdapter.cs`

```csharp
using AegisKernel.Core;
using StackExchange.Redis;

namespace AegisKernel.Adapters.Cache;

public class RedisAdapter : BaseAdapter
{
    private ConnectionMultiplexer? _redis;
    private IDatabase? _db;

    public override async Task Initialize()
    {
        var host = Config<string>("Redis:Host") ?? "localhost";
        var port = Config<int>("Redis:Port") != 0 ? Config<int>("Redis:Port") : 6379;
        
        _redis = await ConnectionMultiplexer.ConnectAsync($"{host}:{port}");
        _db = _redis.GetDatabase();
        
        Console.WriteLine($"Redis connected to {host}:{port}");
    }

    public override async Task Dispose()
    {
        if (_redis != null)
        {
            await _redis.CloseAsync();
            _redis.Dispose();
        }
        await Task.CompletedTask;
    }

    public async Task<string?> Get(string key)
    {
        if (_db == null) return null;
        return await _db.StringGetAsync(key);
    }

    public async Task Set(string key, string value, TimeSpan? expiry = null)
    {
        if (_db != null)
        {
            await _db.StringSetAsync(key, value, expiry);
        }
    }

    public async Task<bool> Delete(string key)
    {
        if (_db == null) return false;
        return await _db.KeyDeleteAsync(key);
    }
}
```

### Email Adapter

**File:** `Adapters/Mail/SmtpAdapter.cs`

```csharp
using AegisKernel.Core;
using System.Net;
using System.Net.Mail;

namespace AegisKernel.Adapters.Mail;

public class SmtpAdapter : BaseAdapter
{
    private SmtpClient? _smtpClient;
    private string _fromEmail = "";

    public override async Task Initialize()
    {
        var host = Config<string>("Mail:SmtpHost") ?? "smtp.gmail.com";
        var port = Config<int>("Mail:SmtpPort") != 0 ? Config<int>("Mail:SmtpPort") : 587;
        var username = Config<string>("Mail:Username");
        var password = Config<string>("Mail:Password");
        _fromEmail = Config<string>("Mail:FromEmail") ?? "noreply@example.com";

        _smtpClient = new SmtpClient(host, port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(username, password)
        };

        Console.WriteLine($"SMTP adapter initialized for {host}:{port}");
        await Task.CompletedTask;
    }

    public override async Task Dispose()
    {
        _smtpClient?.Dispose();
        await Task.CompletedTask;
    }

    public async Task SendEmail(string to, string subject, string body, bool isHtml = false)
    {
        if (_smtpClient == null)
        {
            throw new InvalidOperationException("SMTP client not initialized");
        }

        var message = new MailMessage
        {
            From = new MailAddress(_fromEmail),
            Subject = subject,
            Body = body,
            IsBodyHtml = isHtml
        };
        message.To.Add(to);

        await _smtpClient.SendMailAsync(message);
    }
}
```

## Configuration Example

**appsettings.json:**
```json
{
  "Database": {
    "ConnectionString": "Host=localhost;Database=mydb;Username=user;Password=pass"
  },
  "Redis": {
    "Host": "localhost",
    "Port": 6379
  },
  "Mail": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "FromEmail": "noreply@yourapp.com"
  },
  "ThirdParty": {
    "ApiKey": "your-api-key",
    "BaseUrl": "https://api.example.com"
  }
}
```

## Tips

1. **Singleton:** Each adapter is created once—design accordingly
2. **Thread Safety:** Make sure your adapter is thread-safe (multiple packages may use it simultaneously)
3. **Initialization:** Use `Initialize()` for setup, not the constructor
4. **Cleanup:** Always implement `Dispose()` to release resources
5. **Configuration:** Store all settings in `appsettings.json`, not hardcoded
6. **Error Handling:** Throw exceptions on errors—they'll be caught and logged

## Common Patterns

### Lazy Connection

```csharp
public class DatabaseAdapter : BaseAdapter
{
    private NpgsqlConnection? _connection;

    private async Task<NpgsqlConnection> GetConnection()
    {
        if (_connection == null || _connection.State != ConnectionState.Open)
        {
            var connString = Config<string>("Database:ConnectionString");
            _connection = new NpgsqlConnection(connString);
            await _connection.OpenAsync();
        }
        return _connection;
    }

    public async Task<int> Execute(string sql)
    {
        var conn = await GetConnection();
        await using var cmd = new NpgsqlCommand(sql, conn);
        return await cmd.ExecuteNonQueryAsync();
    }
}
```

### Accessing Other Adapters

```csharp
public class UserService : BaseAdapter
{
    private PgsqlAdapter? _db;
    private MailAdapter? _mail;

    public override async Task Initialize()
    {
        _db = Core.GetAdapter<PgsqlAdapter>();
        _mail = Core.GetAdapter<MailAdapter>();
        await Task.CompletedTask;
    }

    public async Task CreateUserAndNotify(string email, string name)
    {
        // Use database adapter
        if (_db != null)
        {
            await _db.Execute(
                "INSERT INTO users (email, name) VALUES (@email, @name)",
                new { email, name }
            );
        }

        // Use mail adapter
        if (_mail != null)
        {
            await _mail.SendEmail(email, "Welcome!", $"Hi {name}!");
        }
    }
}
```

## Troubleshooting

**Adapter not loading?**
- Check namespace matches folder structure
- Ensure class extends `BaseAdapter`
- Class must be `public`
- Restart server

**Configuration not working?**
- Check key path matches `appsettings.json` structure
- Use colon `:` for nested keys
- Verify type conversion (string, int, bool)

**Can't access in Packages?**
- Use `Core.GetAdapter<YourAdapter>()`
- Check adapter is `public` and auto-loaded
