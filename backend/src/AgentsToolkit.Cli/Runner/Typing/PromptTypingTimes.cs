namespace AgentsToolkit.Cli.Runner.Typing;

/// <summary>
///     The waits of <see cref="PromptTyping" />; an attempt takes at most two <see cref="Show" /> and a
///     <see cref="Stay" />, or a <see cref="StayToSend" /> when it sends.
/// </summary>
internal sealed record PromptTypingTimes
{
    /// <summary>How long the agent has to show a paste.</summary>
    public TimeSpan Show { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>How long a prompt must stay on the screen to count.</summary>
    public TimeSpan Stay { get; init; } = TimeSpan.FromMilliseconds(1500);

    /// <summary>
    ///     How long it must stay before Enter is pressed on it: a question that comes late would take the Enter for its
    ///     answer, and Codex's offer to update starts an install with it.
    /// </summary>
    public TimeSpan StayToSend { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>How often the screen is read meanwhile.</summary>
    public TimeSpan Poll { get; init; } = TimeSpan.FromMilliseconds(100);
}
