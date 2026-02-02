using System.Reflection;
using AegisKernel.Kernel.Runtime;

namespace AegisKernel.Kernel.Bootstrap;

internal static class KernelBootstrap
{
    public static KernelRuntime Initialize(KernelOptions options)
    {
        var assemblies = options.ScanAssembliesFromAppDomain
            ? AppDomain.CurrentDomain.GetAssemblies()
            : Array.Empty<Assembly>();

        var execMap = ExecScanner.Scan(assemblies);
        return new KernelRuntime(execMap);
    }
}