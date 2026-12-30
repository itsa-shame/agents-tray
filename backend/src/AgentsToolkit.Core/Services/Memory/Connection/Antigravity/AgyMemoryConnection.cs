using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Memory.Models;

namespace AgentsToolkit.Core.Services.Memory.Connection.Antigravity;

/// <summary>
///     An Antigravity CLI folder (its <c>--gemini_dir</c>) and the shared memory: the store's MCP server in
///     <c>config/mcp_config.json</c>, its hooks in <c>config/hooks.json</c> and the permission for its tools in the
///     CLI's <c>settings.json</c> (<see cref="AgyMemoryEntries" />). A folder with a server of that name of the user's
///     own gets none of the three.
/// </summary>
public sealed class AgyMemoryConnection : IMemoryConnection
{
    public MemoryConnectionOutcome Apply(string folder, MemoryLink link, bool connected)
    {
        var config = Path.Combine(folder, "config");
        var foreign = false;
        var changed = MemoryFileEdit.Apply(Path.Combine(config, "mcp_config.json"), text =>
        {
            var edited = AgyMemoryEntries.WithServer(text, link, connected, out var taken);
            foreign = taken;
            return edited;
        });
        if (foreign) return MemoryConnectionOutcome.Foreign;

        changed |= MemoryFileEdit.Apply(Path.Combine(config, "hooks.json"),
            text => AgyMemoryEntries.WithHooks(text, link, connected));
        changed |= MemoryFileEdit.Apply(new AntigravityPaths(folder).SettingsFile,
            text => AgyMemoryEntries.WithPermission(text, connected));
        return !changed ? MemoryConnectionOutcome.Unchanged
            : connected ? MemoryConnectionOutcome.Connected
            : MemoryConnectionOutcome.Disconnected;
    }
}
