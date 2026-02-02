using AegisKernel.Core;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddSingleton<AegisCore>();
builder.Services.AddSingleton<WebSocketHandler>();

var app = builder.Build();

// Initialize core
var core = app.Services.GetRequiredService<AegisCore>();
await core.Initialize();

// Enable WebSockets
app.UseWebSockets();

// Handle WebSocket connections on /ws
app.Map("/ws", async (HttpContext context, WebSocketHandler handler) =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        await handler.HandleWebSocketAsync(context, webSocket);
    }
    else
    {
        context.Response.StatusCode = 400;
    }
});

// Return 404 for all other routes
app.Run(async context =>
{
    context.Response.StatusCode = 404;
    await context.Response.WriteAsync("Not Found - Only /ws endpoint is available");
});

var host = builder.Configuration["Server:Host"] ?? "localhost";
var port = builder.Configuration.GetValue<int>("Server:Port", 5000);

app.Run($"http://{host}:{port}");
