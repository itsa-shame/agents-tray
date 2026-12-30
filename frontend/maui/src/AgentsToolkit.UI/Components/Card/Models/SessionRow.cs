using AgentsToolkit.Domain.Agents;
using AgentsToolkit.UI.Components.Tips.Helpers;
using AgentsToolkit.UI.Components.Tips.Models;

namespace AgentsToolkit.UI.Components.Card.Models;

public sealed record SessionRow(
    int Pid,
    long? ProcStart,
    DateTimeOffset StartedAt,
    string SessionId,
    string Title,
    string Details,
    bool Working,
    bool HasPercent,
    double Percent,
    string PercentText,
    bool Warn,
    string Cwd)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>The agent waits for a tool call to be approved.</summary>
    public bool Waiting { get; init; }

    /// <summary>
    ///     The hover tip: full title, agent · subscription · state, context, model, start, folder (
    ///     <see cref="SessionTooltips" />).
    /// </summary>
    public SessionTip Tip { get; init; } = SessionTip.Empty;
}