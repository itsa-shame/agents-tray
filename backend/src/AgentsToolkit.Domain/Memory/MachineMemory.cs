namespace AgentsToolkit.Domain.Memory;

/// <summary>
///     What a server has of the shared memory (docs/shared-memory/PLAN.md, stage M3): the store's build its agents
///     run as a client, whether it holds the link to this computer's store, and whether that store answers there now.
/// </summary>
/// <param name="Version">The build unpacked on the machine; null for none.</param>
/// <param name="Connected">The machine holds the store's address and its own key.</param>
/// <param name="Reachable">The store answered through the link's port when asked.</param>
public sealed record MachineMemory(string? Version, bool Connected, bool Reachable)
{
    /// <summary>A machine that has nothing of the shared memory.</summary>
    public static readonly MachineMemory None = new(null, false, false);

    /// <summary>
    ///     The release archive the machine's build comes from, by its file name (the machine knows its own system);
    ///     null where the store publishes none for it, or the machine is no client of another computer's store.
    /// </summary>
    public string? Archive { get; init; }

    /// <summary>Why the last step for this machine failed (an upload, a key, the link); null when none did.</summary>
    public string? Error { get; init; }
}
