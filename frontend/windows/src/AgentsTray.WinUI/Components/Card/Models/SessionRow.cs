using AgentsTray.Domain.Agents;
using AgentsTray.WinUI.Components.Tips.Helpers;
using AgentsTray.WinUI.Components.Tips.Models;

namespace AgentsTray.WinUI.Components.Card.Models;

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

    /// <summary>The machine the session runs on; null = this computer. Calls about it name it.</summary>
    public string? MachineId { get; init; }

    /// <summary>
    ///     A session of this computer: its window and its folder are here. A server's session has neither yet (its
    ///     terminal comes with a later stage, its folder is the server's): the row offers only Stop.
    /// </summary>
    public bool IsLocal => Domain.Config.Machines.MachineIds.IsLocal(MachineId);

    /// <summary>The agent waits for a tool call to be approved.</summary>
    public bool Waiting { get; init; }

    /// <summary>A server's session that no terminal here shows: a click attaches one again.</summary>
    public bool Detached { get; init; }

    /// <summary>
    ///     The hover tip: full title, agent · subscription · state, context, model, start, folder (
    ///     <see cref="SessionTooltips" />).
    /// </summary>
    public SessionTip Tip { get; init; } = SessionTip.Empty;
}