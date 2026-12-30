namespace AgentsToolkit.Domain.Machines;

/// <summary>How the local backend's link to a server stands (<see cref="MachineConnection" />).</summary>
public enum MachineConnectionState
{
    /// <summary>Connecting now: <c>ssh … relay</c> and the hello (the first time, or again after a loss).</summary>
    Connecting,

    /// <summary>Connected: the server's subscriptions, installs, usage and sessions are in the answers.</summary>
    Connected,

    /// <summary>
    ///     The server could not be reached or refused the login (<see cref="MachineConnection.Problem" /> says why); the
    ///     backend tries again (<see cref="MachineConnection.RetryAt" />).
    /// </summary>
    Unreachable,

    /// <summary>
    ///     The server part is of another build or protocol than this tray: <c>machines.update</c> brings it to this build,
    ///     after which the backend connects again.
    /// </summary>
    NeedsUpdate
}
