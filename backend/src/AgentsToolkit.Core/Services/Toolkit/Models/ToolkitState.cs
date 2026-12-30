namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>The toolkit as its files keep it between passes: the set, and the ledger of each folder it has seen.</summary>
/// <param name="Ledger">By folder id, then by key.</param>
public sealed record ToolkitState(
    IReadOnlyDictionary<ToolkitKey, ToolkitItem> Set,
    IReadOnlyDictionary<string, IReadOnlyDictionary<ToolkitKey, LedgerMark>> Ledger)
{
    /// <summary>A toolkit never enabled, or enabled again after it was disabled: its first pass is a merge.</summary>
    public static ToolkitState Empty { get; } = new(new Dictionary<ToolkitKey, ToolkitItem>(),
        new Dictionary<string, IReadOnlyDictionary<ToolkitKey, LedgerMark>>());

    /// <summary>The folder's mark of the key; null when there is none.</summary>
    public LedgerMark? MarkOf(string folderId, ToolkitKey key)
    {
        return Ledger.TryGetValue(folderId, out var marks) ? marks.GetValueOrDefault(key) : null;
    }
}
