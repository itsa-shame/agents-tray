namespace AgentsTray.Cli.Runner.Typing;

/// <summary>What the screen shows of a pasted prompt.</summary>
internal enum PromptSight
{
    None,
    Shown,

    /// <summary>The agent's placeholder for a long paste.</summary>
    Folded
}
