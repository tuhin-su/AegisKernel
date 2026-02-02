using System.Net.WebSockets;

namespace AegisKernel.Core;

public class ConnectionContext
{
    public string ConnectionId { get; set; } = Guid.NewGuid().ToString();
    public WebSocket WebSocket { get; set; } = null!;
    public string? UserId { get; set; }
    public bool IsAuthenticated { get; set; } = false;
    public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;
    public Dictionary<string, object> Metadata { get; set; } = new();
}
