namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>What one pass decided, before anything is written.</summary>
/// <param name="Set">The set's changed entries: a new value, or null for an entry taken out.</param>
/// <param name="Actions">By folder id; a folder with nothing to do is not listed.</param>
/// <param name="Marks">
///     The ledger's marks known without a write (an entry a folder already holds as the set has it), by folder id then
///     key; null forgets a mark. The marks of what is written follow from what the folders answer.
/// </param>
/// <param name="Conflicts">Every conflict open after the pass, by its id.</param>
public sealed record ToolkitPlan(
    IReadOnlyDictionary<ToolkitKey, ToolkitItem?> Set,
    IReadOnlyDictionary<string, FolderActions> Actions,
    IReadOnlyDictionary<string, IReadOnlyDictionary<ToolkitKey, LedgerMark?>> Marks,
    IReadOnlyList<ToolkitConflict> Conflicts)
{
    /// <summary>For each entry <see cref="Set" /> takes out, the folders whose removal it followed (the history's origin).</summary>
    public IReadOnlyDictionary<ToolkitKey, IReadOnlyList<string>> RemovedBy { get; init; } =
        new Dictionary<ToolkitKey, IReadOnlyList<string>>();
}
