using System.Reflection;

namespace AegisKernel.Kernel.Runtime;

public sealed class KernelRuntime
{
    private readonly Dictionary<string, MethodInfo> _execMap;

    internal KernelRuntime(Dictionary<string, MethodInfo> execMap)
        => _execMap = execMap;

    public void Start()
        => Console.WriteLine("AegisKernel runtime started");

    internal void Execute(string exec, object argv, ExecutionContext ctx)
    {
        if (!_execMap.TryGetValue(exec, out var method))
            throw new Exception("EXEC_NOT_FOUND");

        var instance = Activator.CreateInstance(method.DeclaringType!);
        method.Invoke(instance, new[] { ctx, argv });
    }
}