using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.MachineHost.Hosting;

namespace AgentsToolkit.BackendHost;

/// <summary>
///     How long the backend lives (<see cref="IdleLifetime" />): until a client asks it to exit, or no client has been
///     connected for a while: a short while once one had come (the tray quit or crashed), longer right after the start
///     (its client is still connecting). A setup, update or clean that goes on keeps it too
///     (<see cref="BackendServer.IdleSince" />).
/// </summary>
public static class BackendLifetime
{
    public static readonly TimeSpan IdleAfterClients = IdleLifetime.IdleAfterCompany;

    public static readonly TimeSpan IdleAtStart = IdleLifetime.IdleAtStart;

    /// <summary>Why it ends: "asked to exit", "no clients" or "stopped".</summary>
    public static Task<string> WaitAsync(BackendServer server, CancellationToken stop)
    {
        return IdleLifetime.WaitAsync(() => server.IdleSince, () => server.HadClient, server.ExitRequested,
            "no clients", stop);
    }

    /// <inheritdoc cref="IdleLifetime.IsIdle" />
    public static bool IsIdle(DateTime started, DateTime now, bool hadClient, DateTime? idleSince)
    {
        return IdleLifetime.IsIdle(started, now, hadClient, idleSince);
    }
}
