using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.StatusLine;

/// <summary>
///     The agents' status lines: putting the tray's CLI into their settings (and taking it out), and saving what each
///     reports for the tray. Only the agents with one (<see cref="Agents" />).
/// </summary>
public interface IStatusLineService
{
    /// <summary>The agents that report through a status line: Claude Code, the Antigravity CLI.</summary>
    IReadOnlyList<AgentKind> Agents { get; }

    /// <summary>The agent's settings file with the command that runs <paramref name="cli" />.</summary>
    StatusLineFile FileOf(AgentKind agent, TrayCli cli);

    /// <summary>
    ///     Saves one status-line input of the agent (at most 1 MB of JSON) for the tray. Never throws: a failure here must
    ///     not disturb the agent's session, so it is logged.
    /// </summary>
    void Save(AgentKind agent, Stream input, ILogger logger);
}