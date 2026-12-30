using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>
///     What the toolkit knows of one entry in one folder since its last pass there (docs/shared-toolkit/PLAN.md, K2):
///     the hash of the entry as the folder held it then, or why it was not there, and the set's value it matched.
///     A folder's entry is an edit when it no longer matches its mark.
/// </summary>
/// <param name="Hash">The <see cref="FolderEntry.NativeHash" /> left there; null when the entry was not there.</param>
/// <param name="Base">The <see cref="ToolkitItem.NeutralHash" /> of the set's value then; null when the set had none.</param>
public sealed record LedgerMark(string? Hash, string? Base)
{
    /// <summary>Why the entry was not written there; null when it is there or was never asked to be.</summary>
    public NotHereReason? NotHere { get; init; }
}
