using AgentsTray.Backend.Rpc;

namespace AgentsTray.BackendHost;

/// <summary>
///     How long the backend lives: until a client asks it to exit, or no client has been connected for a while — a
///     short while once one had come (the tray quit or crashed), longer right after the start (its client is still
///     connecting).
/// </summary>
public static class BackendLifetime
{
    public static readonly TimeSpan IdleAfterClients = TimeSpan.FromSeconds(3);

    public static readonly TimeSpan IdleAtStart = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan CheckEvery = TimeSpan.FromMilliseconds(250);

    /// <summary>Why it ends: "asked to exit" or "no clients".</summary>
    public static async Task<string> WaitAsync(BackendServer server, CancellationToken cancel)
    {
        var started = DateTime.UtcNow;
        var hadClient = false;
        while (!cancel.IsCancellationRequested)
        {
            if (server.ExitRequested.IsCompleted) return "asked to exit";

            var idleSince = server.IdleSince;
            if (idleSince is null)
            {
                hadClient = true;
            }
            else
            {
                var idle = DateTime.UtcNow - idleSince.Value;
                if (hadClient ? idle >= IdleAfterClients : DateTime.UtcNow - started >= IdleAtStart) return "no clients";
            }

            await Task.WhenAny(server.ExitRequested, Task.Delay(CheckEvery, cancel)).ConfigureAwait(false);
        }

        return "cancelled";
    }
}
