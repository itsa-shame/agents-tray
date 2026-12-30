using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>What a connected folder holds of the toolkit's kinds at the start of a pass.</summary>
/// <param name="FolderId">The folder's id in the toolkit's ledger (machine and subscription).</param>
/// <param name="Entries">Its entries by key; the tray's own entries are not among them.</param>
/// <param name="Formats">
///     The kinds the folder's agent keeps, each with the format of its entries' own texts (null when its entries have
///     none beside their form, as skills).
/// </param>
public sealed record FolderSnapshot(
    string FolderId,
    IReadOnlyDictionary<ToolkitKey, FolderEntry> Entries,
    IReadOnlyDictionary<ToolkitKind, string?> Formats)
{
    /// <summary>
    ///     A server's folder: it is given entries and gives none. What is changed, added or removed there is no edit of the
    ///     toolkit's (docs/server-access/PLAN.md, decision 5).
    /// </summary>
    public bool ReceivesOnly { get; init; }

    /// <summary>For a folder that only receives: which entries it may have; null = every one.</summary>
    public Func<ToolkitKey, bool>? Allowed { get; init; }

    public bool MayHave(ToolkitKey key)
    {
        return Allowed?.Invoke(key) != false;
    }
}
