namespace AgentsToolkit.Cli.Runner.Typing;

/// <summary>The console the runner shares with its agent, as the typing of a prompt needs it.</summary>
internal interface IRunnerConsole
{
    /// <summary>Whether the agent reads single keys (no line editing or echo by the console): its interface is up.</summary>
    bool ReadsKeys { get; }

    /// <summary>Whether everything written to the input has been read.</summary>
    bool InputRead { get; }

    /// <summary>The visible rows, joined with line feeds.</summary>
    string Screen();

    /// <summary>The characters into the input, as if typed.</summary>
    void Write(string text);

    /// <summary>The Enter key, as a user presses it: outside a paste it sends the input.</summary>
    void PressEnter();
}
