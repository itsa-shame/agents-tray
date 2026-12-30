namespace AgentsToolkit.Domain.Launch;

/// <summary>A session opened for an agent with a prompt (<c>launch.openSession</c>).</summary>
/// <param name="Launch">What the launch came to, as for any launch.</param>
/// <param name="Prompt">What became of the prompt; null when nothing was started.</param>
/// <param name="PromptFile">
///     The file that holds a prompt too long for the agent to show; the input then names the file. Null when the input got
///     the prompt itself.
/// </param>
public sealed record OpenedSession(LaunchOutcome Launch, PromptOutcome? Prompt = null, string? PromptFile = null)
{
    /// <summary>
    ///     What names the session to <c>machine.launches.prompt</c>; on a server its tmux session too. Null in what a client
    ///     is answered.
    /// </summary>
    public string? Ticket { get; init; }
}
