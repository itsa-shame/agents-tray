using AgentsToolkit.Core.Services.Memory.Models;

namespace AgentsToolkit.Core.Services.Memory;

/// <summary>
///     The shared memory's store on this computer (docs/shared-memory/PLAN.md): its pinned build, its data folder and
///     its server. The backend decides when it runs; this makes it ready and runs it.
/// </summary>
public interface IMemoryStore : IDisposable
{
    string Version { get; }

    /// <summary>Whether the pinned build is unpacked here.</summary>
    bool Installed { get; }

    /// <summary>Whether the server runs (it may not answer yet).</summary>
    bool Running { get; }

    /// <summary>Where the program is (or will be); empty where the store has no build for this system.</summary>
    string Executable { get; }

    string DataFolder { get; }

    /// <summary>The loopback port of the running server.</summary>
    int? Port { get; }

    /// <summary>The server ended by itself.</summary>
    event EventHandler? Exited;

    /// <summary>The build downloaded and unpacked, unless it is.</summary>
    /// <param name="progress">The download's bytes so far and its size.</param>
    /// <exception cref="MemoryException">No build for this system; the download, its hash or the unpacking failed.</exception>
    Task InstallAsync(Action<long, long> progress, CancellationToken cancel);

    /// <summary>The data folder prepared, the server started, and waited for until it answers.</summary>
    /// <exception cref="MemoryException">The setup failed, or the server did not start or does not answer.</exception>
    Task StartAsync(CancellationToken cancel);

    void Stop();

    /// <summary>
    ///     Everything the store holds removed (<see cref="Store.MemoryDataWipe" />): every page with its
    ///     history, the index with the sessions, the observations and the servers' keys, and what its hooks still
    ///     had queued. The store is stopped first (its files are in use while it runs) and is not started again
    ///     here; its configuration, its port and its root token stay.
    /// </summary>
    /// <exception cref="MemoryException">The store has no build here, or its data could not be removed.</exception>
    void Clear();

    /// <summary>The data folder's size in bytes; null when it cannot be read.</summary>
    long? DataBytes();
}
