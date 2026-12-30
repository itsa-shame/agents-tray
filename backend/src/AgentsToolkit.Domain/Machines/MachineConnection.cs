namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     How the local backend's link to a server stands now (<c>machines.list</c>, <c>machines.changed</c>): one per
///     stored server, never stored itself. While a server is unreachable its subscriptions and their last usage stay in
///     the answers, its sessions do not (docs/protocol/README.md, Machines).
/// </summary>
/// <param name="Since">When the link came into this state.</param>
public sealed record MachineConnection(MachineConnectionState State, DateTimeOffset Since)
{
    /// <summary>Why the server is unreachable or needs an update; null while connecting or connected.</summary>
    public ServerProblem? Problem { get; init; }

    /// <summary>The raw text behind the problem (ssh's message, the builds); never prose, never a secret.</summary>
    public string? Detail { get; init; }

    /// <summary>The server part's build when it is not this tray's (<see cref="MachineConnectionState.NeedsUpdate" />).</summary>
    public string? Build { get; init; }

    /// <summary>When the backend tries again; null while connecting or connected.</summary>
    public DateTimeOffset? RetryAt { get; init; }

    public bool IsConnected => State == MachineConnectionState.Connected;
}
