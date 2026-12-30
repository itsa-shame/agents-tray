using AgentsToolkit.Core.Services.Memory.Connection;
using AgentsToolkit.Core.Services.Memory.Models;

namespace AgentsToolkit.Core.Services.Memory.Abstractions;

/// <summary>
///     What ties one agent's folder to the shared memory's store (docs/shared-memory/PLAN.md, decision 5): the store's
///     MCP entry, its lifecycle hooks, and what else that agent needs to use them. The tray keeps these entries as it
///     keeps a status line: its own are set or removed, everything else in the files stays.
/// </summary>
public interface IMemoryConnection
{
    /// <summary>Brings a subscription's folder to connected or not.</summary>
    /// <exception cref="IOException">A file cannot be read or written.</exception>
    /// <exception cref="UnauthorizedAccessException">A file or its folder is not writable.</exception>
    /// <exception cref="FormatException">A file is not what the agent writes there; it is left as it is.</exception>
    MemoryConnectionOutcome Apply(string folder, MemoryLink link, bool connected);
}
