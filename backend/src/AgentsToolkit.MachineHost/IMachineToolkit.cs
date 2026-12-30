using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.MachineHost;

/// <summary>
///     A machine's folders in the shared toolkit of the computer that links it (docs/shared-toolkit/PLAN.md, U5, K5;
///     docs/protocol/relay.md): the toolkit's set and ledger stay on that computer; the machine reads and writes its own
///     subscriptions' folders when a pass asks. A subscription is named by its id on the machine.
/// </summary>
public interface IMachineToolkit
{
    /// <summary>The machine's subscriptions connected to the toolkit whose folders are there.</summary>
    Task<IReadOnlyList<string>> FoldersAsync(CancellationToken cancel);

    /// <summary>A subscription's folder, read for a pass.</summary>
    Task<ToolkitSnapshotData> ReadAsync(string accountId, CancellationToken cancel);

    /// <summary>
    ///     Writes and removes as a pass asks, what is replaced or removed copied first into the machine's own backup of
    ///     the pass named by <paramref name="label" /> (<c>yyyyMMdd-HHmmss</c>); not the entries in <paramref name="own" />,
    ///     which the toolkit put there: a backup would keep their keys on the machine.
    /// </summary>
    Task<IReadOnlyList<ToolkitOutcomeData>> ApplyAsync(string accountId, IReadOnlyList<ToolkitWriteData> writes,
        IReadOnlyList<string> removes, IReadOnlyList<string> own, string label, CancellationToken cancel);

    /// <summary>What the folder would make of each entry, nothing written.</summary>
    Task<IReadOnlyList<ToolkitNotesData>> CheckAsync(string accountId, IReadOnlyList<ToolkitWriteData> items,
        CancellationToken cancel);

    /// <summary>
    ///     The install id of the computer whose toolkit the machine's folders follow (docs/shared-toolkit/PLAN.md, K13):
    ///     the asking one's when they follow none yet.
    /// </summary>
    Task<string> ClaimAsync(string installId, CancellationToken cancel);

    /// <summary>
    ///     The install id of the computer whose toolkit the machine's folders follow; null when they follow none. Nothing
    ///     is written: a preview asks this before the toolkit is enabled.
    /// </summary>
    Task<string?> OwnerAsync(CancellationToken cancel);

    /// <summary>
    ///     Whether a toolkit follows the machine: its own copies between folders (a sync with a master, a new folder)
    ///     then leave the toolkit's kinds alone (K11). Disabled by its owner, the machine follows no computer's
    ///     toolkit any more: the next one to link it claims it.
    /// </summary>
    Task SetEnabledAsync(bool enabled, CancellationToken cancel);
}
