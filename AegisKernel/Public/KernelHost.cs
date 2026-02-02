namespace AegisKernel;

using AegisKernel.Kernel.Bootstrap;
using AegisKernel.Kernel.Runtime;

public static class KernelHost
{
    public static KernelRuntime Build(KernelOptions options)
        => KernelBootstrap.Initialize(options);
}