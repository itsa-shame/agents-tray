using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Abstractions;

/// <summary>
///     A subscription's folder connected to the shared toolkit, on this computer or on a server: read whole at the
///     start of a pass, then asked to write and remove what the pass decided. A server's folder answers through its
///     link, so a pass reads and writes it as one call each.
/// </summary>
public interface IToolkitFolder
{
    /// <summary>The folder's id in the toolkit's ledger: the machine and the subscription.</summary>
    string Id { get; }

    /// <summary>Every entry of the toolkit's kinds the folder holds, the tray's own left out.</summary>
    /// <exception cref="IOException">The folder cannot be read now (an entry that is not understood, a lost link).</exception>
    FolderSnapshot Read();

    /// <summary>
    ///     Writes and removes as asked; what it replaces or removes is first copied into the backup of the pass named by
    ///     <paramref name="backupLabel" />. One entry that fails does not stop the others.
    /// </summary>
    /// <exception cref="IOException">The folder cannot be reached at all.</exception>
    IReadOnlyList<ApplyOutcome> Apply(FolderActions actions, string backupLabel);

    /// <summary>What the folder would make of each entry, nothing written.</summary>
    /// <exception cref="IOException">The folder cannot be reached.</exception>
    IReadOnlyList<EntryNotes> Check(IReadOnlyList<ToolkitItem> items);
}
