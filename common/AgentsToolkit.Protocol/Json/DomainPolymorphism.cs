using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Protocol.Json;

/// <summary>
///     Domain's closed hierarchies (an abstract record and the records nested in it) on the wire: each case carries
///     <c>"kind"</c>, the case's name in camelCase (<c>{"kind": "run", "spec": …}</c>), without attributes in Domain. Each
///     case also needs its metadata in <see cref="ProtocolJsonContext" />.
/// </summary>
public static class DomainPolymorphism
{
    public const string KindProperty = "kind";

    // typeof literals only: the trimmer keeps the nested types CasesOf asks for.
    private static readonly Dictionary<Type, IReadOnlyList<Type>> Hierarchies = new()
    {
        [typeof(SwitchPlan)] = CasesOf(typeof(SwitchPlan)),
        [typeof(LaunchOutcome)] = CasesOf(typeof(LaunchOutcome)),
        [typeof(SessionStopOutcome)] = CasesOf(typeof(SessionStopOutcome)),
        [typeof(FolderMapOutcome)] = CasesOf(typeof(FolderMapOutcome))
    };

    public static void Apply(JsonTypeInfo info)
    {
        if (!Hierarchies.TryGetValue(info.Type, out var cases)) return;

        var options = new JsonPolymorphismOptions
        {
            TypeDiscriminatorPropertyName = KindProperty,
            UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization
        };
        foreach (var derived in cases)
            options.DerivedTypes.Add(new JsonDerivedType(derived, JsonNamingPolicy.CamelCase.ConvertName(derived.Name)));
        info.PolymorphismOptions = options;
    }

    /// <summary>The cases of a hierarchy: its nested records that derive from it.</summary>
    public static IReadOnlyList<Type> CasesOf(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicNestedTypes)] Type hierarchy)
    {
        return hierarchy.GetNestedTypes().Where(nested => nested.IsSubclassOf(hierarchy)).ToList();
    }
}
