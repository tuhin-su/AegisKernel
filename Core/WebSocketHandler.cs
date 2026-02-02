using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace AegisKernel.Core;

public class WebSocketHandler
{
    private readonly AegisCore _core;
    private readonly ILogger<WebSocketHandler> _logger;

    public WebSocketHandler(AegisCore core, ILogger<WebSocketHandler> logger)
    {
        _core = core;
        _logger = logger;
    }

    public async Task HandleWebSocketAsync(HttpContext httpContext, WebSocket webSocket)
    {
        var context = new ConnectionContext
        {
            WebSocket = webSocket
        };

        _core.AddConnection(context);

        try
        {
            var buffer = new byte[1024 * 4];

            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None
                );

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await webSocket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Closing",
                        CancellationToken.None
                    );
                }
                else if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    
                    // Execute in isolated task
                    _ = Task.Run(async () => await ProcessMessage(context, message));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "WebSocket error for connection {ConnectionId}", context.ConnectionId);
        }
        finally
        {
            _core.RemoveConnection(context.ConnectionId);
        }
    }

    private async Task ProcessMessage(ConnectionContext context, string message)
    {
        try
        {
            var request = JsonSerializer.Deserialize<ClientRequest>(message);
            
            if (request == null)
            {
                await _core.SendError(context, "Invalid request format");
                return;
            }

            // Extract JWT token if provided and store in context metadata
            if (!string.IsNullOrEmpty(request.Token))
            {
                context.Metadata["jwt_token"] = request.Token;
            }

            // Handle special cases
            if (request.Exec == "core.setUserId" && request.Args != null && request.Args.Length > 0)
            {
                var userId = request.Args[0].GetString();
                if (userId != null)
                {
                    _core.SetUserId(context.ConnectionId, userId);
                    await _core.Send(context, new { message = "User ID set successfully" });
                }
                return;
            }

            // Invoke the requested method
            var result = await _core.InvokeMethod(context, request.Exec, request.Args ?? Array.Empty<JsonElement>());
            
            await _core.Send(context, result ?? new { message = "Success" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message for connection {ConnectionId}", context.ConnectionId);
            await _core.SendError(context, ex.Message);
        }
    }

    private class ClientRequest
    {
        public string Exec { get; set; } = string.Empty;
        public JsonElement[]? Args { get; set; }
        public string? Token { get; set; } // JWT token for authentication
    }
}
