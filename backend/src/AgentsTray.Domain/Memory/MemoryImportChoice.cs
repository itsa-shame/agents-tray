namespace AgentsTray.Domain.Memory;

/// <summary>A group of notes chosen for an import: a project and a type, as <see cref="MemoryImportGroup" /> names them.</summary>
public sealed record MemoryImportChoice(string Project, string Type);
