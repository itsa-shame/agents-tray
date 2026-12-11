using AgentsTray.Backend.Rpc;

namespace AgentsTray.BackendHost;

/// <summary>
///     How long the backend lives: until a client asks it to exit, the host is told to stop (a server's SIGTERM), or no
///     company has been connected for a while — a short while once some had come (the tray quit or crashed), longer
///     right after the start (its client is still connecting). Company is a client; in server mode a runner too
///     (<see cref="BackendServer.IdleSince" />).
/// </summary>
public static class BackendLifetime
{
    public static readonly TimeSpan IdleAfterClients = TimeSpan.FromSeconds(3);

    public static readonly TimeSpan IdleAtStart = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan CheckEvery = TimeSpan.FromMilliseconds(250);

    /// <summary>Why it ends: "asked to exit", "no clients" or "stopped".</summary>
    /// <param name="stop">The host's stop (a server's SIGTERM); the backend then ends as cleanly as when asked.</param>
    public static async Task<string> WaitAsync(BackendServer server, CancellationToken stop)
    {
        var started = DateTime.UtcNow;
        var hadClient = false;
        while (!stop.IsCancellationRequested)
        {
            if (server.ExitRequested.IsCompleted) return "asked to exit";

            var idleSince = server.IdleSince;
            hadClient |= idleSince is null;
            if (IsIdle(started, DateTime.UtcNow, hadClient, idleSince)) return "no clients";

            try
            {
                await Task.WhenAny(server.ExitRequested, Task.Delay(CheckEvery, stop)).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        return "stopped";
    }

    /// <summary>
    ///     Whether the backend has had no company long enough to end: <see cref="IdleAfterClients" /> after the last left,
    ///     <see cref="IdleAtStart" /> after the start when none came.
    /// </summary>
    /// <param name="idleSince">When the last company left (or the start); null while some is connected.</param>
    public static bool IsIdle(DateTime started, DateTime now, bool hadClient, DateTime? idleSince)
    {
        if (idleSince is not { } since) return false;

        return hadClient ? now - since >= IdleAfterClients : now - started >= IdleAtStart;
    }
}
