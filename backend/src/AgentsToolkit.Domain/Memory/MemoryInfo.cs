namespace AgentsToolkit.Domain.Memory;

/// <summary>
///     The shared memory's store as this computer has it (<c>memory.info</c>, <c>memory.changed</c>;
///     docs/shared-memory/PLAN.md): one store for every connected subscription, downloaded when shared memory is first
///     enabled and run by the backend in the tray's own data folder.
/// </summary>
/// <param name="Version">The store's version the tray uses.</param>
public sealed record MemoryInfo(string Version)
{
    /// <summary>The setting: shared memory is wanted on this computer.</summary>
    public bool Enabled { get; init; }

    public MemoryState State { get; init; }

    /// <summary>Whether that version is downloaded and unpacked here.</summary>
    public bool Installed { get; init; }

    /// <summary>Where its program is (or will be).</summary>
    public string Executable { get; init; } = "";

    /// <summary>Its data folder: the pages, the index, the token.</summary>
    public string DataFolder { get; init; } = "";

    /// <summary>The store's address on this computer while it runs (loopback only).</summary>
    public string? Url { get; init; }

    /// <summary>The download's bytes so far and its size, while <see cref="MemoryState.Downloading" />.</summary>
    public long? DownloadedBytes { get; init; }

    public long? DownloadBytes { get; init; }

    /// <summary>The data folder's size; only <c>memory.info</c> measures it.</summary>
    public long? DataBytes { get; init; }

    /// <summary>Why it is <see cref="MemoryState.Failed" />, with the store's or the system's own words.</summary>
    public MemoryProblem? Problem { get; init; }

    public string? Error { get; init; }
}
