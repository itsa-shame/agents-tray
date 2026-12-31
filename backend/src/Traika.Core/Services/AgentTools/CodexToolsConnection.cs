using System.Globalization;
using Traika.Core.Services.Agents.Codex;
using Traika.Core.Services.Memory.Connection;
using Traika.Core.Services.Memory.Connection.Codex;

namespace Traika.Core.Services.AgentTools;

/// <summary>The entry in a Codex <c>config.toml</c>: the table <c>[mcp_servers.traika]</c>.</summary>
internal sealed class CodexToolsConnection : IToolsConnection
{
    public string SkillsFolder => CodexSubscriptions.Skills.RelativePath;

    public bool? Apply(string folder, ToolsServer? server)
    {
        var foreign = false;
        var changed = MemoryFileEdit.Apply(Path.Combine(folder, "config.toml"), text =>
        {
            var edited = CodexServerTables.With(text, ToolsServer.Name, ToolsServer.IsOwn, Block(server), out var taken);
            foreign = taken && server is not null;
            return edited;
        });
        return foreign ? null : changed;
    }

    private static IReadOnlyList<string> Block(ToolsServer? server)
    {
        return server is null
            ? []
            :
            [
                $"[{CodexServerTables.TableOf(ToolsServer.Name)}]",
                $"command = {CodexServerTables.Text(server.Command)}",
                $"args = [{string.Join(", ", server.Arguments.Select(CodexServerTables.Text))}]",
                .. server.Token is null
                    ? Array.Empty<string>()
                    : [$"env = {{ {ToolsServer.TokenVariable} = {CodexServerTables.Text(server.Token)} }}"],
                "tool_timeout_sec = " + ToolsServer.ToolTime.TotalSeconds.ToString("0", CultureInfo.InvariantCulture)
            ];
    }
}
