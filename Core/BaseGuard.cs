namespace AegisKernel.Core;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public abstract class BaseGuard : Attribute
{
    public string ErrorMessage { get; protected set; } = "Guard validation failed";

    public abstract Task<bool> Execute(ConnectionContext context, AegisCore core);
}
