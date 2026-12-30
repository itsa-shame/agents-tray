namespace AgentsToolkit.Domain.Memory;

/// <summary>Where the shared memory's store stands on this computer.</summary>
public enum MemoryState
{
    /// <summary>Shared memory is not enabled; nothing runs.</summary>
    Off,

    /// <summary>The store's pinned build is being downloaded (<see cref="MemoryInfo.DownloadedBytes" />).</summary>
    Downloading,

    /// <summary>The build is in place; its data folder is prepared and the store is starting.</summary>
    Starting,

    /// <summary>The store runs and answers.</summary>
    Running,

    /// <summary>Enabled, but not running: <see cref="MemoryInfo.Problem" /> says why.</summary>
    Failed
}
