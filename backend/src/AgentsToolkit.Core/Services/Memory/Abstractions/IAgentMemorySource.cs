using AgentsToolkit.Core.Services.Memory.Models;

namespace AgentsToolkit.Core.Services.Memory.Abstractions;

/// <summary>
///     What an agent keeps as its own memory, read as notes for the import into the shared memory
///     (docs/shared-memory/PLAN.md, stage M7): one interface for every agent, handed out by
///     <see cref="Agents.Abstractions.IAgent.OwnMemory" />, so the import knows no agent's files. A source only reads.
/// </summary>
public interface IAgentMemorySource
{
    /// <summary>The product the memory is of, as a page's last line names it: Claude Code, Codex, Antigravity.</summary>
    string Product { get; }

    /// <summary>The types the agent's notes have, in the order they are listed; <see cref="AgentMemoryNote.OtherType" /> comes after them.</summary>
    IReadOnlyList<string> Types { get; }

    /// <summary>
    ///     The notes of one of the agent's folders (a subscription's): empty when the agent keeps none there. A file
    ///     that cannot be read is left out.
    /// </summary>
    IReadOnlyList<AgentMemoryNote> Read(string folder);
}
