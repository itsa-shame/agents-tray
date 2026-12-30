using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Connection;

namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>The entry in a JSON file's <c>mcpServers</c> map (Claude Code's <c>.claude.json</c>, Antigravity's <c>mcp_config.json</c>).</summary>
/// <param name="skillsFolder">The agent's skills in its folder.</param>
/// <param name="fileOf">The file of an agent's folder.</param>
/// <param name="entry">What the agent wants besides the command and its arguments.</param>
internal sealed class JsonToolsConnection(string skillsFolder, Func<string, string> fileOf, Action<JsonObject> entry)
    : IToolsConnection
{
    public string SkillsFolder => skillsFolder;

    private const string Key = "mcpServers";

    public bool? Apply(string folder, ToolsServer? server)
    {
        var foreign = false;
        var file = fileOf(folder);
        var changed = MemoryFileEdit.Apply(file,
            text => MemoryJson.Edit(text, Path.GetFileName(file), root => foreign = !Edit(root, server)));
        return foreign ? null : changed;
    }

    private bool Edit(JsonObject root, ToolsServer? server)
    {
        var servers = root[Key] as JsonObject;
        if (servers?[ToolsServer.Name] is { } existing &&
            !ToolsServer.IsOwn(MemoryJson.Text((existing as JsonObject)?["command"])))
            return server is null;

        if (server is null)
        {
            servers?.Remove(ToolsServer.Name);
            return true;
        }

        if (servers is null)
        {
            servers = [];
            root[Key] = servers;
        }

        var wanted = server.Entry();
        entry(wanted);
        servers[ToolsServer.Name] = wanted;
        return true;
    }
}
