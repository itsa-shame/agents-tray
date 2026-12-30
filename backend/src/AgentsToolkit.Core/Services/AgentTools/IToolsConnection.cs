namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>Where an agent keeps the tray's MCP server, and the skill about it, in one of its folders.</summary>
public interface IToolsConnection
{
    /// <summary>The agent's skills in its folder (<see cref="ToolsSkill" />).</summary>
    string SkillsFolder { get; }

    /// <summary>Sets the entry, or removes the tray's own when <paramref name="server" /> is null; everything else stays.</summary>
    /// <returns>Whether the file was changed; null when the name is taken by an entry of the user's own, which stays.</returns>
    /// <exception cref="IOException">The file cannot be read or written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or its folder is not writable.</exception>
    /// <exception cref="FormatException">The file is not what the agent writes there; it is left as it is.</exception>
    bool? Apply(string folder, ToolsServer? server);
}
