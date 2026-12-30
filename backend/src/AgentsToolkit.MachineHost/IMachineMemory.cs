using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.MachineHost;

/// <summary>
///     A machine's part of the shared memory when the store runs on another computer (docs/shared-memory/PLAN.md,
///     decisions 7 to 9; docs/protocol/relay.md): the store's build its agents run as a client, the link (the loopback
///     port the relay forwards, and the machine's own key), and the projects of its folder copies. The computer that
///     runs the store has no such part: it answers <see cref="MachineMemory.None" /> and refuses the rest.
/// </summary>
public interface IMachineMemory
{
    /// <summary>What the machine has now; whether the store answers is asked through the link's port.</summary>
    Task<MachineMemory> StateAsync(CancellationToken cancel);

    /// <summary>
    ///     The store's build unpacked from the archive an upload kept in <paramref name="stagedFolder" /> (its pinned
    ///     hash checked once more), then the archive removed.
    /// </summary>
    Task<MachineMemory> InstallAsync(string stagedFolder, CancellationToken cancel);

    /// <summary>
    ///     The link written (the port and the machine's key, for the owner alone) with the routes of the folder copies,
    ///     then the store's entries put into the folders of the machine's connected subscriptions.
    /// </summary>
    /// <param name="key">The machine's new key; null: the key it holds stays, and only the port changes.</param>
    Task<MachineMemory> ConnectAsync(int port, string? key, IReadOnlyList<MemoryRoute> routes, CancellationToken cancel);

    /// <summary>The routes of the folder copies alone (a copy was added or removed).</summary>
    Task SetRoutesAsync(IReadOnlyList<MemoryRoute> routes, CancellationToken cancel);

    /// <summary>The link and the routes removed, and the store's entries taken out of every folder; the build stays.</summary>
    Task<MachineMemory> DisconnectAsync(CancellationToken cancel);
}
