using AgentsToolkit.Core.Services.Agents.Models;

namespace AgentsToolkit.Core.Services.Agents.Abstractions;

/// <summary>
///     How the agent runs without a terminal: the prompt through its standard input, never on the command line, and its
///     answer as JSON on its standard output.
/// </summary>
public interface IAgentHeadless
{
    /// <summary>The arguments of an interactive launch (the tray's and the configuration's) made a headless run's.</summary>
    IReadOnlyList<string> Arguments(IReadOnlyList<string> launch);

    /// <summary>The prompt as the agent reads it.</summary>
    string Input(string prompt);

    /// <summary>The run's outcome in all it wrote; lines that do not read are skipped.</summary>
    HeadlessAnswer Read(string output);
}
