using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.MachineHost;

/// <summary>
///     What agents may do with other agents on a machine (docs/open-session/PLAN.md): open a session with a prompt in its
///     input, run an agent without a terminal. Each is refused while the machine's settings do not allow it.
/// </summary>
public interface IMachineLaunches
{
    /// <summary>The prompt of a session did not get into its input (raised off the caller's thread).</summary>
    event EventHandler<UntypedPrompt>? PromptNotTyped;

    /// <summary>
    ///     Opens the session and answers at once: its prompt is <see cref="PromptOutcome.Waiting" />, and its
    ///     <see cref="OpenedSession.Ticket" /> names it to <see cref="PromptAsync" />. On a server the ticket names the
    ///     tmux session too, so a terminal can attach while the agent still asks something.
    /// </summary>
    /// <param name="send">Send the prompt once it stands in the input; otherwise the user does.</param>
    Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, bool send);

    /// <summary>What became of the session's prompt, or <see cref="PromptOutcome.Waiting" /> after 45 s.</summary>
    Task<PromptOutcome> PromptAsync(string ticket);

    /// <param name="caller">The process that asks, on this machine; 0 when it is not told.</param>
    Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, int caller);

    /// <summary>A headless run now, or as it ended when that is within <paramref name="waitSeconds" /> (at most 60).</summary>
    Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds);

    Task<HeadlessRun> StopHeadlessAsync(string id);
}
