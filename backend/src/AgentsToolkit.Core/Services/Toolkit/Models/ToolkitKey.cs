using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>
///     Names an entry of the shared toolkit: its kind and its name inside the kind. Written as <c>kind/name</c>
///     (<c>skills/review</c>, <c>servers/my docs</c>), the form the toolkit's files and its conflicts use.
/// </summary>
public sealed record ToolkitKey(ToolkitKind Kind, string Name) : IComparable<ToolkitKey>
{
    /// <summary>The kinds the toolkit carries, in the order its passes take them.</summary>
    public static readonly IReadOnlyList<ToolkitKind> Kinds =
        [ToolkitKind.Skills, ToolkitKind.Rules, ToolkitKind.Agents, ToolkitKind.Servers];

    public int CompareTo(ToolkitKey? other)
    {
        if (other is null) return 1;

        var byKind = Kind.CompareTo(other.Kind);
        return byKind != 0 ? byKind : string.CompareOrdinal(Name, other.Name);
    }

    public override string ToString()
    {
        return $"{CodeOf(Kind)}/{Name}";
    }

    /// <summary>A key from its written form.</summary>
    /// <exception cref="FormatException">The text names no kind of the toolkit.</exception>
    public static ToolkitKey Parse(string text)
    {
        var slash = text.IndexOf('/');
        if (slash > 0)
            foreach (var kind in Kinds)
                if (CodeOf(kind) == text[..slash])
                    return new ToolkitKey(kind, text[(slash + 1)..]);

        throw new FormatException($"'{text}' names no entry of the toolkit.");
    }

    public static string CodeOf(ToolkitKind kind)
    {
        return kind switch
        {
            ToolkitKind.Skills => "skills",
            ToolkitKind.Rules => "rules",
            ToolkitKind.Agents => "agents",
            ToolkitKind.Servers => "servers",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }
}
