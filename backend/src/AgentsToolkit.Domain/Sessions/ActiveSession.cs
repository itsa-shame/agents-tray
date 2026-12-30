using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Sessions;

/// <summary>A running agent session as the card shows it.</summary>
public sealed record ActiveSession(
    int Pid,
    string SessionId,
    string Title,
    SessionStatus Status,
    string Cwd,
    string AccountId,
    int? ContextPercent,
    long? UsedTokens,
    long? WindowTokens,
    string? Model,
    DateTimeOffset StartedAt,
    long? ProcStart)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>The machine the session runs on; null = this computer. With <see cref="Pid" /> it names the session.</summary>
    public string? MachineId { get; init; }

    /// <summary>
    ///     A server's session that runs in the tray's tmux (docs/remote-agents/PLAN.md, Launching): the launch that started
    ///     it, which names its tmux session and the local terminal that shows it. Null for every other session.
    /// </summary>
    public string? Launch { get; init; }

    /// <summary>
    ///     True for a server's session in the tray's tmux that no local terminal shows now (it was closed, the connection
    ///     was lost, this computer restarted): <c>sessions.attach</c> opens one again. Null otherwise, never false.
    /// </summary>
    public bool? Detached { get; init; }

    /// <summary>
    ///     True for an agent another one runs without a terminal (<c>launch.runHeadless</c>): there is no window to bring
    ///     forward, only the run to stop. Null otherwise, never false.
    /// </summary>
    public bool? Headless { get; init; }

    public bool Working => Status == SessionStatus.Busy;

    public bool IsHeadless => Headless == true;

    /// <summary>Whether the session waits on its server for a terminal to attach (<see cref="Detached" />).</summary>
    public bool IsDetached => Detached == true;

    public string FolderName => FolderNameOf(Cwd);

    public static string FolderNameOf(string path)
    {
        var trimmed = path.TrimEnd('\\', '/');
        var name = Path.GetFileName(trimmed);
        return name.Length > 0 ? name : path;
    }
}