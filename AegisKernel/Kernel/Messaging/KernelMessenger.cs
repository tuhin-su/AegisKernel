using System.Text.Json;

namespace AegisKernel.Kernel.Runtime;

internal static class KernelMessenger
{
    private static readonly HashSet<string> Connections = new();

    public static void Register(string id) => Connections.Add(id);
    public static void Unregister(string id) => Connections.Remove(id);

    public static void Send(string id, object payload)
        => Console.WriteLine($"Send[{id}] {JsonSerializer.Serialize(payload)}");

    public static void SendAll(object payload)
    {
        foreach (var c in Connections) Send(c, payload);
    }

    public static void SendExcept(string except, object payload)
    {
        foreach (var c in Connections)
            if (c != except) Send(c, payload);
    }

    public static void SendGroups(string[] groups, object payload)
        => SendAll(payload);
}