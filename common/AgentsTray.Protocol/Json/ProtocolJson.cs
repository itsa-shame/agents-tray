using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace AgentsTray.Protocol.Json;

/// <summary>
///     How the protocol writes Domain's models: camelCase names, enums as camelCase strings (also as dictionary keys),
///     nulls left out, computed properties (no setter) not written, Domain's collections through
///     <see cref="DomainWire" />, its closed hierarchies with a <c>"kind"</c> (<see cref="DomainPolymorphism" />).
/// </summary>
public static class ProtocolJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            IgnoreReadOnlyProperties = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { DomainPolymorphism.Apply } }
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        foreach (var converter in DomainWire.Converters) options.Converters.Add(converter);
        options.MakeReadOnly();
        return options;
    }
}
