using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Protocol.Models;

/// <summary>
///     What a runner says first (<see cref="RunnerProtocol.Attach" />): the protocol it speaks, its own process and the
///     agent's it started, the agent, subscription and folder of the launch, what it can do on its system
///     (<see cref="RunnerProtocol.CanFocus" />, <see cref="RunnerProtocol.CanStop" />) and its build.
/// </summary>
/// <param name="Pid">The runner's process: an ancestor of every process of the session.</param>
/// <param name="AgentPid">The process the runner started (the agent, or the script that starts it).</param>
/// <param name="Tty">The runner's terminal device on macOS and Linux (<c>/dev/ttys003</c>, <c>/dev/pts/2</c>); null on Windows.</param>
/// <param name="Launch">
///     The IDE launch request it came from (<c>run --launch</c>: an IDE helper's terminal), so the backend asks that helper to
///     show it; null in a terminal. The local runner of a server's session (<paramref name="Machine" />) names that
///     session's launch here, in a terminal too.
/// </param>
/// <param name="Machine">
///     The server whose session the run shows (<c>run --machine</c>: the local runner wraps the <c>ssh</c> that attaches to
///     the session's tmux); null for an agent of this computer.
/// </param>
/// <param name="ServerLaunch">
///     On a server, the launch of the tray's tmux session the run serves (<c>run --server-launch</c>, started by
///     <c>attach</c>): the server's backend names it on the session (<c>ActiveSession.Launch</c>); null elsewhere.
/// </param>
/// <param name="Ticket">
///     The launch's ticket (<c>run --ticket</c>): the backend types the prompt waiting for it (<see cref="RunnerProtocol.Type" />);
///     null for a launch without a prompt.
/// </param>
public sealed record RunnerAttach(
    int Protocol,
    int Pid,
    int AgentPid,
    AgentKind Agent,
    string AccountId,
    string Folder,
    IReadOnlyList<string> Can,
    DateTimeOffset StartedAt,
    string? Build = null,
    string? Tty = null,
    string? Launch = null,
    string? Machine = null,
    string? ServerLaunch = null,
    string? Ticket = null);
