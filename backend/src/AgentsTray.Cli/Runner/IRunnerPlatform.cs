using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;

namespace AgentsTray.Cli.Runner;

/// <summary>
///     What a runner does on its system for the backend (<see cref="RunnerProtocol" />). Made before the agent starts, so
///     the session is the runner's from its first process; disposed when the run ends.
/// </summary>
internal interface IRunnerPlatform : IDisposable
{
    /// <summary>The methods it serves (<see cref="RunnerProtocol.CanFocus" />, <see cref="RunnerProtocol.CanStop" />).</summary>
    IReadOnlyList<string> Can { get; }

    /// <summary>Set once a stop the backend asked for has ended the session: the run then ends as a success.</summary>
    bool Stopped { get; }

    /// <summary>The runner's terminal device on macOS and Linux (<see cref="RunnerAttach.Tty" />); null on Windows.</summary>
    string? Tty { get; }

    /// <summary>Selects the runner's terminal tab and names the window to bring forward.</summary>
    /// <param name="pid">The session's process the backend asked about; refused when it is not the runner's.</param>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: not the runner's process.</exception>
    RunnerFocusResult Focus(int pid);

    /// <summary>Ends every process of the session, but the runner itself and <paramref name="spare" /> with what it started.</summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: not the runner's process.</exception>
    RunnerStopResult Stop(int pid, int spare);
}
