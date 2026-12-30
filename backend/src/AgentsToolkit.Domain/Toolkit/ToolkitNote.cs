namespace AgentsToolkit.Domain.Toolkit;

/// <summary>One thing a preview tells about an entry (<see cref="ToolkitNoteKind" />), with its own detail.</summary>
public sealed record ToolkitNote(ToolkitNoteKind Kind, string? Detail = null);
