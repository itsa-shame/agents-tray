using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AgentsTray.Protocol.Json;

namespace AgentsTray.Linux.Codegen;

/// <summary>
///     <see cref="ProtocolJson.Options" /> for the generator. The protocol's own contracts (its compile-time metadata,
///     with the closed hierarchies' "kind") answer first; reflection only adds the shapes the protocol never sends as a
///     whole, such as a sample list (<c>IReadOnlyList&lt;SwitchPlan&gt;</c>), whose elements still come from the protocol.
/// </summary>
internal static class CodegenJson
{
    public static JsonSerializerOptions Options { get; } = new(ProtocolJson.Options)
    {
        TypeInfoResolver = JsonTypeInfoResolver.Combine(ProtocolJson.Options.TypeInfoResolver, new DefaultJsonTypeInfoResolver())
    };
}
