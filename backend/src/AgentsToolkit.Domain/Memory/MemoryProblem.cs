namespace AgentsToolkit.Domain.Memory;

/// <summary>Why the shared memory's store is not running (docs/shared-memory/PLAN.md); the clients word each.</summary>
public enum MemoryProblem
{
    /// <summary>The store publishes no build for this system.</summary>
    Unsupported,

    /// <summary>The download failed or was cut short (the part kept goes on at the next try).</summary>
    Download,

    /// <summary>What came is not the pinned archive (its hash differs): it was thrown away.</summary>
    HashMismatch,

    /// <summary>The archive could not be unpacked into the install folder.</summary>
    Install,

    /// <summary>The store's data folder could not be made or configured.</summary>
    Setup,

    /// <summary>The store did not start, does not answer, or stopped by itself.</summary>
    Start
}
