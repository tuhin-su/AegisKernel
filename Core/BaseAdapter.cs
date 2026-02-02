namespace AegisKernel.Core;

public abstract class BaseAdapter
{
    protected AegisCore Core { get; set; } = null!;

    public void SetCore(AegisCore core)
    {
        Core = core;
    }

    public virtual Task Initialize()
    {
        return Task.CompletedTask;
    }

    public virtual Task Dispose()
    {
        return Task.CompletedTask;
    }

    protected T? Config<T>(string key)
    {
        return Core.Config<T>(key);
    }
}
