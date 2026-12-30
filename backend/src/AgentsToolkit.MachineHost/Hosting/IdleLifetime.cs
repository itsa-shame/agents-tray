namespace AgentsToolkit.MachineHost.Hosting;

/// <summary>
///     How long a process that serves a channel lives: until it is asked to exit, until it is stopped, or until it has
///     had no company for <see cref="IdleAfterCompany" />; one that never had any ends <see cref="IdleAtStart" /> after
///     its start (whoever started it is still connecting right after the start).
/// </summary>
public static class IdleLifetime
{
    public static readonly TimeSpan IdleAfterCompany = TimeSpan.FromSeconds(3);

    public static readonly TimeSpan IdleAtStart = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan CheckEvery = TimeSpan.FromMilliseconds(250);

    /// <summary>Why it ends: "asked to exit", <paramref name="idleReason" /> or "stopped".</summary>
    /// <param name="idleSince">When the last company left (or the start); null while some is connected.</param>
    /// <param name="hadCompany">
    ///     Whether any company ever came, as the channel's server remembers it: company that came and went between two
    ///     looks here (a link of a fraction of a second) counts too.
    /// </param>
    /// <param name="exitRequested">Ends when the process was asked to exit.</param>
    /// <param name="stop">The host's stop (SIGTERM); the process then ends as cleanly as when asked.</param>
    public static async Task<string> WaitAsync(Func<DateTime?> idleSince, Func<bool> hadCompany, Task exitRequested,
        string idleReason, CancellationToken stop)
    {
        var started = DateTime.UtcNow;
        while (!stop.IsCancellationRequested)
        {
            if (exitRequested.IsCompleted) return "asked to exit";

            var since = idleSince();
            if (IsIdle(started, DateTime.UtcNow, since is null || hadCompany(), since)) return idleReason;

            try
            {
                await Task.WhenAny(exitRequested, Task.Delay(CheckEvery, stop)).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        return "stopped";
    }

    /// <summary>
    ///     Whether the process has had no company long enough to end: <see cref="IdleAfterCompany" /> after the last left,
    ///     <see cref="IdleAtStart" /> after the start when none came.
    /// </summary>
    /// <param name="idleSince">When the last company left (or the start); null while some is connected.</param>
    public static bool IsIdle(DateTime started, DateTime now, bool hadCompany, DateTime? idleSince)
    {
        if (idleSince is not { } since) return false;

        return hadCompany ? now - since >= IdleAfterCompany : now - started >= IdleAtStart;
    }
}
