namespace AgentsTray.Domain.Transfer;

/// <summary>One thing a preview tells about an entry (<see cref="TransferNoteKind" />), with its own detail.</summary>
public sealed record TransferNote(TransferNoteKind Kind, string? Detail = null);
