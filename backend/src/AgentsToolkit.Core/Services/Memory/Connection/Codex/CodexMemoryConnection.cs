using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Memory.Models;

namespace AgentsToolkit.Core.Services.Memory.Connection.Codex;

/// <summary>
///     A Codex folder (its <c>CODEX_HOME</c>) and the shared memory: the store's MCP server in <c>config.toml</c>
///     (<see cref="CodexMemoryConfig" />) and its hooks in <c>hooks.json</c> (<see cref="CodexMemoryEntries" />).
/// </summary>
public sealed class CodexMemoryConnection : IMemoryConnection
{
    public MemoryConnectionOutcome Apply(string folder, MemoryLink link, bool connected)
    {
        var foreign = false;
        var changed = MemoryFileEdit.Apply(Path.Combine(folder, "config.toml"), text =>
        {
            var edited = CodexMemoryConfig.With(text, link, connected, out var taken);
            foreign = taken;
            return edited;
        });
        if (foreign) return MemoryConnectionOutcome.Foreign;

        changed |= MemoryFileEdit.Apply(Path.Combine(folder, "hooks.json"),
            text => CodexMemoryEntries.WithHooks(text, link, connected));
        return !changed ? MemoryConnectionOutcome.Unchanged
            : connected ? MemoryConnectionOutcome.Connected
            : MemoryConnectionOutcome.Disconnected;
    }
}
