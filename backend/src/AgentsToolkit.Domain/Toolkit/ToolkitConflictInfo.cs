namespace AgentsToolkit.Domain.Toolkit;

/// <summary>
///     What a pass cannot decide alone (docs/shared-toolkit/PLAN.md, U2, U3, K5): an entry with different values, a
///     value against its removal, or a folder that lost many entries at once. Its entries are not written anywhere until
///     a variant is chosen.
/// </summary>
/// <param name="Id">Names it in a choice: the entry's <c>kind/name</c>, or <c>removed:&lt;folder&gt;</c>.</param>
public sealed record ToolkitConflictInfo(string Id, IReadOnlyList<ToolkitVariantInfo> Variants)
{
    /// <summary>The entry's kind; null for a mass removal.</summary>
    public ToolkitKind? Kind { get; init; }

    /// <summary>The entry's name; null for a mass removal.</summary>
    public string? Name { get; init; }

    /// <summary>The folder that lost the entries (a mass removal); null for an entry's conflict.</summary>
    public string? RemovedIn { get; init; }

    /// <summary>A mass removal's entries, as <c>kind/name</c>; empty for an entry's conflict.</summary>
    public IReadOnlyList<string> Keys { get; init; } = [];
}
