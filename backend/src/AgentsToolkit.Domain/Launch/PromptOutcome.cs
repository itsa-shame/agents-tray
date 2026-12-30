namespace AgentsToolkit.Domain.Launch;

/// <summary>What became of the prompt of a session opened for an agent (<see cref="OpenedSession" />).</summary>
public enum PromptOutcome
{
    /// <summary>The input shows it; the user reads and sends it.</summary>
    Typed,

    /// <summary>The input holds it behind the agent's placeholder for a long paste.</summary>
    Folded,

    /// <summary>
    ///     Not typed yet: the session has not opened, or the agent asks something before its input (trust the folder, sign
    ///     in). The tray goes on trying.
    /// </summary>
    Waiting,

    /// <summary>The session opened, but the prompt did not get into its input.</summary>
    NotTyped,

    /// <summary>No session of the launch opened in time.</summary>
    NotOpened,

    /// <summary>The session opened where the tray cannot type (no pseudo terminal could be made).</summary>
    Unsupported,

    /// <summary>It stood in the input and was sent with Enter, as the agent that asked may.</summary>
    Sent
}
