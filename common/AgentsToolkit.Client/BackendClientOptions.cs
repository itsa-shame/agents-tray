namespace AgentsToolkit.Client;

/// <summary>Where a client finds the backend and how it starts one.</summary>
/// <param name="InstanceDir">The folder of the backend's lock and channel (the data folder's <c>backend</c>).</param>
/// <param name="ClientName">Who connects, for the backend's log.</param>
/// <param name="Executable">The backend to start when its channel is not there; null: never start one.</param>
/// <param name="Arguments">The started backend's switches (the CLI's path, made-up data…).</param>
public sealed record BackendClientOptions(
    string InstanceDir,
    string ClientName,
    string? Executable = null,
    IReadOnlyList<string>? Arguments = null)
{
    /// <summary>How long a started backend has to open its channel.</summary>
    public TimeSpan StartTimeout { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>
    ///     Whether a started backend gets none of this process's stdin, stdout and stderr (the CLI's <c>relay</c>: they are
    ///     the SSH channel, which a backend holding them would keep open after relay ended).
    /// </summary>
    public bool DetachStdio { get; init; }
}
