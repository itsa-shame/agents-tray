using AgentsToolkit.Core.Services.Sessions.Abstractions;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Sessions;

/// <summary>
///     The live sessions of every agent with the limits they report, which agents are installed and signed in, and the
///     clean-up of the records the agents' status lines leave. Each agent reads its own (<see cref="IAgentSessions" />);
///     a failure reading one agent does not hide the others.
/// </summary>
public interface ISessionsService
{
    /// <summary>Every agent read, at one moment. Runs on a background thread.</summary>
    SessionsScan Scan();

    /// <summary>The agents whose executable is found; looked for at most once a minute (it touches every PATH folder).</summary>
    IReadOnlyList<AgentKind> Installed();

    /// <summary>The agents whose sessions are read: the installed ones, and those read either way (Claude).</summary>
    IReadOnlyList<AgentKind> AgentsToRead();

    IAgentSessions SessionsOf(AgentKind agent);

    /// <summary>Drops stale status records and launch markers; runs once at startup on a background thread.</summary>
    void Housekeeping();
}