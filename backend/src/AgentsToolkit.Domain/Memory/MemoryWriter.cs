using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Memory;

/// <summary>Who wrote a version of a page of the shared memory (docs/memory-browser/PLAN.md); what is not known is null.</summary>
/// <param name="Kind">What wrote it.</param>
public sealed record MemoryWriter(MemoryWriterKind Kind)
{
    public static MemoryWriter Unknown { get; } = new(MemoryWriterKind.Unknown);

    /// <summary>The agent that wrote it; of an import, the agent whose notes were imported.</summary>
    public AgentKind? Agent { get; init; }

    /// <summary>The subscription the agent ran under.</summary>
    public string? AccountId { get; init; }

    /// <summary>The agent's session.</summary>
    public string? SessionId { get; init; }

    /// <summary>The server the agent ran on; null for this computer.</summary>
    public string? MachineId { get; init; }
}
