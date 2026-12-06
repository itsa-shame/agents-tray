using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Protocol.Json;

/// <summary>
///     Domain's closed hierarchies (an abstract record and the records nested in it) on the wire: each case carries
///     <c>"kind"</c>, the case's name in camelCase (<c>{"kind": "run", "spec": …}</c>), without attributes in Domain.
/// </summary>
public static class DomainPolymorphism
{
    public const string KindProperty = "kind";

    private static readonly Type[] Hierarchies = [typeof(SwitchPlan), typeof(LaunchOutcome), typeof(SessionStopOutcome)];

    public static void Apply(JsonTypeInfo info)
    {
        if (!Hierarchies.Contains(info.Type)) return;

        var options = new JsonPolymorphismOptions
        {
            TypeDiscriminatorPropertyName = KindProperty,
            UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization
        };
        foreach (var derived in CasesOf(info.Type))
            options.DerivedTypes.Add(new JsonDerivedType(derived, JsonNamingPolicy.CamelCase.ConvertName(derived.Name)));
        info.PolymorphismOptions = options;
    }

    /// <summary>The cases of a hierarchy: its nested records that derive from it.</summary>
    public static IReadOnlyList<Type> CasesOf(Type hierarchy)
    {
        return hierarchy.GetNestedTypes().Where(nested => nested.IsSubclassOf(hierarchy)).ToList();
    }
}
