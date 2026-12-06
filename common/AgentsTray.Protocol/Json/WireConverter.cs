using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgentsTray.Protocol.Json;

/// <summary>
///     A domain value that has no shape JSON reads back by itself (an immutable collection with a private constructor)
///     written as a plain wire shape and built back from it with the value's own methods.
/// </summary>
public sealed class WireConverter<T, TWire>(Func<T, TWire> toWire, Func<TWire, T> fromWire) : JsonConverter<T>
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var wire = JsonSerializer.Deserialize<TWire>(ref reader, options)
                   ?? throw new JsonException($"{typeof(T).Name}: null is not a value.");
        return fromWire(wire);
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, toWire(value), options);
    }
}
