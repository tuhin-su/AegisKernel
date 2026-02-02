namespace AegisKernel.Kernel.Runtime;

public sealed class ExecutionContext
{
    public string ConnectionId { get; }
    public string? UserId { get; }

    internal ExecutionContext(string connectionId, string? userId)
    {
        ConnectionId = connectionId;
        UserId = userId;
    }

    public void Send(object message) =>
        KernelMessenger.Send(ConnectionId, message);

    public void SendAll(object message) =>
        KernelMessenger.SendAll(message);

    public void SendExceptMe(object message) =>
        KernelMessenger.SendExcept(ConnectionId, message);

    public void SendGroups(string[] groups, object message) =>
        KernelMessenger.SendGroups(groups, message);
}