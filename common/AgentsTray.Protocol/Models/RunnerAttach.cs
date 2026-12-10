using AgentsTray.Domain.Agents;

namespace AgentsTray.Protocol.Models;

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
///     show it; null in a terminal.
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
    string? Launch = null);
