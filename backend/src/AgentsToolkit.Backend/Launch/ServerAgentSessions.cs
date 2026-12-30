using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Launch;

/// <summary>
///     Keeps every linked server at what this computer's tokens allow agents to do with other agents
///     (<see cref="AppConfig.AgentTokens" />), or at nothing while the user has not let the server have it
///     (<see cref="ServerAccess" />): told when its link comes up and when either changes. No token goes there: a
///     server's agents all run as one user, so any of them could use it. A server that several computers link follows
///     the one that told it last.
/// </summary>
internal sealed class ServerAgentSessions(MachineLinks links, AppState state, ServerAccess access,
    ILogger<ServerAgentSessions> logger)
{
    private readonly Lock _gate = new();

    /// <summary>What each link was told, by server id; a new link is told again.</summary>
    private readonly Dictionary<string, (ServerLink Link, AgentSessions Allowed)> _told = new(StringComparer.Ordinal);

    private int _started;

    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1) return;

        links.StateChanged += (_, _) => TellAll();
        state.Changed += (_, _) => TellAll();
        access.Changed += (_, _) => TellAll();
        TellAll();
    }

    private void TellAll()
    {
        foreach (var connection in links.All)
        {
            if (connection.Link is not { } link) continue;

            var allowed = access.Of(link.Machine.Id).AgentSessions ? state.Config.AgentTokens.Allowed : AgentSessions.None;
            lock (_gate)
            {
                if (_told.TryGetValue(link.Machine.Id, out var told) && ReferenceEquals(told.Link, link) &&
                    told.Allowed == allowed)
                    continue;

                _told[link.Machine.Id] = (link, allowed);
            }

            _ = TellAsync(link, allowed);
        }
    }

    private async Task TellAsync(ServerLink link, AgentSessions allowed)
    {
        try
        {
            await new ServerMachineHost(link).Settings.SetAgentSessionsAsync(allowed).ConfigureAwait(false);
        }
        catch (BackendException error)
        {
            logger.LogWarning("agent sessions: the server {Server} was not told: {Message}", link.Machine.Id, error.Message);
            lock (_gate)
            {
                if (_told.TryGetValue(link.Machine.Id, out var told) && ReferenceEquals(told.Link, link))
                    _told.Remove(link.Machine.Id);
            }
        }
    }
}
