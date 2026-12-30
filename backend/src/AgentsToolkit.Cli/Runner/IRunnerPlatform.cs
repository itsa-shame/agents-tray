using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Runner;

/// <summary>
///     What a runner does on its system for the backend (<see cref="RunnerProtocol" />). Made before the agent starts, so
///     the session is the runner's from its first process; disposed when the run ends.
/// </summary>
internal interface IRunnerPlatform : IDisposable
{
    /// <summary>The methods it serves (<see cref="RunnerProtocol.CanFocus" />, …).</summary>
    IReadOnlyList<string> Can { get; }

    /// <summary>Set once a stop the backend asked for has ended the session: the run then ends as a success.</summary>
    bool Stopped { get; }

    /// <summary>The stop asked to close the whole window (<see cref="CloseWindow" /> once the run ended).</summary>
    bool CloseWindowAsked { get; }

    /// <summary>The runner's terminal device on macOS and Linux (<see cref="RunnerAttach.Tty" />); null on Windows.</summary>
    string? Tty { get; }

    /// <summary>Selects the runner's terminal tab and names the window to bring forward.</summary>
    /// <param name="pid">The session's process the backend asked about; refused when it is not the runner's.</param>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: not the runner's process.</exception>
    RunnerFocusResult Focus(int pid);

    /// <summary>Ends every process of the session, but the runner itself and <paramref name="spare" /> with what it started.</summary>
    /// <param name="closeWindow">Close the whole window that holds the runner's tab once the run ended.</param>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: not the runner's process.</exception>
    RunnerStopResult Stop(int pid, int spare, bool closeWindow);

    /// <summary>One attempt to paste a prompt into the agent's input.</summary>
    /// <param name="secondUnfolds">The agent shows a folded paste in full when it is pasted once more.</param>
    /// <param name="send">Press Enter once the prompt has stayed on the screen; without it the user sends it.</param>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: an empty prompt.</exception>
    RunnerTypeResult Type(string text, bool secondUnfolds, bool send);

    /// <summary>
    ///     Closes the window that holds the runner's tab, every tab in it (a stop that asked for it, once the run ended):
    ///     Windows Terminal's window, which asks first when other tabs are open. Nothing where the runner's tab is its
    ///     window's only one (a window of its own closes with the run) or the window is an IDE's (its plugin closes it).
    /// </summary>
    void CloseWindow();
}
