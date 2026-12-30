namespace AgentsToolkit.Sandbox.Services.Terminal;

/// <summary>The terminal an emulated agent runs in, reading single keys as an agent's interface does.</summary>
internal interface IAgentConsole
{
    /// <summary>What was typed next; empty when the terminal went.</summary>
    /// <exception cref="IOException">The terminal cannot be read.</exception>
    string Read();

    void Write(string text);
}
