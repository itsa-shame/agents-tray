using System.Text.Json;
using AgentsToolkit.Protocol.Json;

namespace AgentsToolkit.Protocol.Rpc;

/// <summary>A message's named parameters (<c>"params": {…}</c>), read with the protocol's JSON.</summary>
public readonly struct RpcParams(JsonElement element)
{
    public static readonly RpcParams None = new(default);

    /// <summary>A required parameter; missing or of another shape: <see cref="RpcErrorCodes.InvalidParams" />.</summary>
    public T Get<T>(string name)
    {
        if (!TryFind(name, out var value) || value.ValueKind == JsonValueKind.Null)
            throw RpcException.BadParams($"Missing parameter {name}.");

        return Read<T>(name, value) ?? throw RpcException.BadParams($"Parameter {name} is null.");
    }

    /// <summary>The parameters as one value (a notification's): its object read as <typeparamref name="T" />.</summary>
    public T As<T>()
    {
        if (element.ValueKind != JsonValueKind.Object) throw RpcException.BadParams("The parameters are not an object.");

        return Read<T>("params", element) ?? throw RpcException.BadParams("The parameters are null.");
    }

    /// <summary>An optional parameter: null when missing or null.</summary>
    public T? Optional<T>(string name)
    {
        return TryFind(name, out var value) && value.ValueKind != JsonValueKind.Null ? Read<T>(name, value) : default;
    }

    private bool TryFind(string name, out JsonElement value)
    {
        value = default;
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value);
    }

    private static T? Read<T>(string name, JsonElement value)
    {
        try
        {
            return value.Deserialize(ProtocolJson.Info<T>());
        }
        catch (Exception error) when (error is JsonException or NotSupportedException or ArgumentException)
        {
            throw RpcException.BadParams($"Parameter {name}: {error.Message}");
        }
    }
}
