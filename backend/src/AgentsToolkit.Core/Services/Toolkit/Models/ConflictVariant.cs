namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>One answer to a conflict: a value of the entry, its removal, or, after a mass removal, putting it back.</summary>
/// <param name="Id">Names the variant in a choice; the same as long as what it holds is the same.</param>
/// <param name="Folders">The folders that hold or made it; <see cref="ToolkitConflict.Toolkit" /> for the set's own value.</param>
public sealed record ConflictVariant(string Id, IReadOnlyList<string> Folders)
{
    public const string RemovedId = "removed";
    public const string RestoreId = "restore";

    /// <summary>The value this variant keeps; null when the variant removes the entry or puts entries back.</summary>
    public ToolkitItem? Item { get; init; }
}
