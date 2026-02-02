using System.Reflection;

namespace AegisKernel.Kernel.Runtime;

internal static class ExecScanner
{
    public static Dictionary<string, MethodInfo> Scan(Assembly[] assemblies)
    {
        var map = new Dictionary<string, MethodInfo>();

        foreach (var asm in assemblies)
        foreach (var type in asm.GetTypes())
        {
            if (!type.IsClass || type.IsAbstract) continue;

            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public))
            {
                if (method.GetParameters().Length == 2)
                    map[$"{type.Name}.{method.Name}"] = method;
            }
        }

        return map;
    }
}