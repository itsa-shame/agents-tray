using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Memory;

/// <summary>A group of notes chosen for an import: an agent, a project and a type, as <see cref="MemoryImportGroup" /> names them.</summary>
public sealed record MemoryImportChoice(AgentKind Agent, string Project, string Type);
