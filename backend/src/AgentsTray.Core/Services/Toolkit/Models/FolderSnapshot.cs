using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Toolkit.Models;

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
    IReadOnlyDictionary<TransferKind, string?> Formats);
