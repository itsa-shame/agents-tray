using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Memory.Models;

namespace AgentsToolkit.Core.Services.Memory.Connection.Claude;

/// <summary>
///     A Claude Code folder and the shared memory: the store's MCP server in the folder's <c>.claude.json</c> (beside
///     the main folder, inside any other) and its hooks in <c>settings.json</c> (<see cref="ClaudeMemoryEntries" />).
/// </summary>
public sealed class ClaudeMemoryConnection(ClaudePaths main) : IMemoryConnection
{
    public MemoryConnectionOutcome Apply(string folder, MemoryLink link, bool connected)
    {
        var foreign = false;
        var changed = MemoryFileEdit.Apply(main.GlobalConfigFileOf(folder), text =>
        {
            var edited = ClaudeMemoryEntries.WithServer(text, link, connected, out var taken);
            foreign = taken;
            return edited;
        });
        if (foreign) return MemoryConnectionOutcome.Foreign;

        changed |= MemoryFileEdit.Apply(Path.Combine(folder, "settings.json"),
            text => ClaudeMemoryEntries.WithHooks(text, link, connected));
        return !changed ? MemoryConnectionOutcome.Unchanged
            : connected ? MemoryConnectionOutcome.Connected
            : MemoryConnectionOutcome.Disconnected;
    }
}
