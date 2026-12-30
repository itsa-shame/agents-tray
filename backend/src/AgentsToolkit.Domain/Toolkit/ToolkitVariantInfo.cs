namespace AgentsToolkit.Domain.Toolkit;

/// <summary>One answer to a conflict.</summary>
/// <param name="Id">Names it in a choice; the same while what it holds is the same.</param>
/// <param name="Folders">The folders that hold or made it, as <c>local/work</c>; <c>toolkit</c> for the set's own value.</param>
public sealed record ToolkitVariantInfo(string Id, IReadOnlyList<string> Folders)
{
    public ToolkitVariantKind Kind { get; init; }

    /// <summary>The value to read: its own text, or its form written out; null for a removal or a restore.</summary>
    public string? Text { get; init; }
}
