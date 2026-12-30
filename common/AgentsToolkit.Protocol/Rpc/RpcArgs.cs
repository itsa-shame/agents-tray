using System.Text.Json;
using AgentsToolkit.Protocol.Json;

namespace AgentsToolkit.Protocol.Rpc;

/// <summary>
///     A call's named parameters (<c>"params": {"agent": …, "id": …}</c>), each written as the type its caller declared, so
///     a hierarchy writes its kind, through the protocol's compile-time metadata (no reflection over an anonymous object).
/// </summary>
public sealed class RpcArgs
{
    private readonly (string Name, object? Value, Type Type)[] _args;

    private RpcArgs(params (string Name, object? Value, Type Type)[] args)
    {
        _args = args;
    }

    /// <summary>An empty object: <c>"params": {}</c>.</summary>
    public static RpcArgs Empty { get; } = new();

    public static RpcArgs Of<T1>(string name1, T1 value1)
    {
        return new RpcArgs((name1, value1, typeof(T1)));
    }

    public static RpcArgs Of<T1, T2>(string name1, T1 value1, string name2, T2 value2)
    {
        return new RpcArgs((name1, value1, typeof(T1)), (name2, value2, typeof(T2)));
    }

    public static RpcArgs Of<T1, T2, T3>(string name1, T1 value1, string name2, T2 value2, string name3, T3 value3)
    {
        return new RpcArgs((name1, value1, typeof(T1)), (name2, value2, typeof(T2)), (name3, value3, typeof(T3)));
    }

    public static RpcArgs Of<T1, T2, T3, T4>(string name1, T1 value1, string name2, T2 value2, string name3, T3 value3,
        string name4, T4 value4)
    {
        return new RpcArgs((name1, value1, typeof(T1)), (name2, value2, typeof(T2)), (name3, value3, typeof(T3)),
            (name4, value4, typeof(T4)));
    }

    public static RpcArgs Of<T1, T2, T3, T4, T5>(string name1, T1 value1, string name2, T2 value2, string name3,
        T3 value3, string name4, T4 value4, string name5, T5 value5)
    {
        return new RpcArgs((name1, value1, typeof(T1)), (name2, value2, typeof(T2)), (name3, value3, typeof(T3)),
            (name4, value4, typeof(T4)), (name5, value5, typeof(T5)));
    }

    public static RpcArgs Of<T1, T2, T3, T4, T5, T6>(string name1, T1 value1, string name2, T2 value2, string name3,
        T3 value3, string name4, T4 value4, string name5, T5 value5, string name6, T6 value6)
    {
        return new RpcArgs((name1, value1, typeof(T1)), (name2, value2, typeof(T2)), (name3, value3, typeof(T3)),
            (name4, value4, typeof(T4)), (name5, value5, typeof(T5)), (name6, value6, typeof(T6)));
    }

    internal void Write(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        foreach (var (name, value, type) in _args)
        {
            writer.WritePropertyName(name);
            JsonSerializer.Serialize(writer, value, ProtocolJson.Options.GetTypeInfo(type));
        }

        writer.WriteEndObject();
    }
}
