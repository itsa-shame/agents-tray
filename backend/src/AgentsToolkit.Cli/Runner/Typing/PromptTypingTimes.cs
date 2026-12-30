namespace AgentsToolkit.Cli.Runner.Typing;

/// <summary>The waits of <see cref="PromptTyping" />; an attempt takes at most two <see cref="Show" /> and a <see cref="Stay" />.</summary>
internal sealed record PromptTypingTimes
{
    /// <summary>How long the agent has to show a paste.</summary>
    public TimeSpan Show { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>How long a prompt must stay on the screen to count.</summary>
    public TimeSpan Stay { get; init; } = TimeSpan.FromMilliseconds(1500);

    /// <summary>How often the screen is read meanwhile.</summary>
    public TimeSpan Poll { get; init; } = TimeSpan.FromMilliseconds(100);
}
