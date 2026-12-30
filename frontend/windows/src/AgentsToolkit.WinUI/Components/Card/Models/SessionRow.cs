using AgentsToolkit.Domain.Agents;
using AgentsToolkit.WinUI.Components.Tips.Helpers;
using AgentsToolkit.WinUI.Components.Tips.Models;

namespace AgentsToolkit.WinUI.Components.Card.Models;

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

    /// <summary>A session of this computer: its window and its folder are here.</summary>
    public bool IsLocal => Domain.Config.Machines.MachineIds.IsLocal(MachineId);

    /// <summary>A server's session: the row carries its machine's mark.</summary>
    public bool IsServer => !IsLocal;

    /// <summary>The server's name, the row's machine mark; empty for this computer.</summary>
    public string MachineName { get; init; } = "";

    /// <summary>The agent waits for a tool call to be approved.</summary>
    public bool Waiting { get; init; }

    /// <summary>A server's session that no terminal here shows: a click attaches one again.</summary>
    public bool Detached { get; init; }

    /// <summary>An agent another one runs without a terminal: a click does nothing, Stop ends the run.</summary>
    public bool Headless { get; init; }

    /// <summary>A terminal is being attached to this detached session (its attach was asked, no terminal shows it yet).</summary>
    public bool Attaching { get; init; }

    /// <summary>The local folder mapped to a server's session's folder (Open folder opens it); null when there is none.</summary>
    public string? LocalFolder { get; init; }

    /// <summary>The session's folder has conflicts or a diverged branch: the mark opens their place in the settings.</summary>
    public bool HasConflicts { get; init; }

    /// <summary>"Go to window": this computer's session, or a server's that a terminal here shows.</summary>
    public bool ShowFocus => !Headless && (IsLocal || !Detached);

    /// <summary>"Attach a terminal": a server's session no terminal here shows, while no attach is on its way.</summary>
    public bool ShowAttach => IsServer && Detached && !Attaching;

    /// <summary>Open folder: this computer's folder, or the local folder a server's session's copy is of.</summary>
    public bool CanOpenFolder => IsLocal || LocalFolder is not null;

    public string? FolderToOpen => IsLocal ? Cwd : LocalFolder;

    /// <summary>
    ///     The hover tip: full title, agent · subscription · state, context, model, start, folder (
    ///     <see cref="SessionTooltips" />).
    /// </summary>
    public SessionTip Tip { get; init; } = SessionTip.Empty;
}
