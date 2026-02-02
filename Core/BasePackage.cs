namespace AegisKernel.Core;

public abstract class BasePackage
{
    protected AegisCore Core { get; set; } = null!;
    protected ConnectionContext Context { get; set; } = null!;

    public void SetContext(AegisCore core, ConnectionContext context)
    {
        Core = core;
        Context = context;
    }

    protected async Task Send(object data)
    {
        await Core.Send(Context, data);
    }

    protected async Task SendTo(string userId, object data)
    {
        await Core.SendTo(userId, data);
    }

    protected async Task SendGroup(string[] userIds, object data)
    {
        await Core.SendGroup(userIds, data);
    }

    protected async Task SendExemptGroup(string[] userIds, object data)
    {
        await Core.SendExemptGroup(userIds, data);
    }

    protected async Task SendExemptMe(object data)
    {
        await Core.SendExemptMe(Context, data);
    }
}
