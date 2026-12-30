namespace AgentsToolkit.Protocol.Models;

/// <summary>How one attempt to paste a prompt into the agent's input ended (<see cref="RunnerProtocol.Type" />).</summary>
public enum RunnerTyping
{
    /// <summary>The input shows the prompt; nothing sent it.</summary>
    Typed,

    /// <summary>The input holds the prompt behind the agent's placeholder ("[Pasted text #1 …]").</summary>
    Folded,

    /// <summary>The agent does not read single keys yet; nothing was pasted. Worth another attempt.</summary>
    NotReady,

    /// <summary>The agent read the paste and shows nothing of it: a question before the input. Worth another attempt.</summary>
    Ignored,

    /// <summary>The agent has not read the paste yet; it may still appear, so another attempt could double it.</summary>
    Unread,

    /// <summary>The prompt stood in the input and Enter was pressed on it, as the call asked.</summary>
    Sent
}
