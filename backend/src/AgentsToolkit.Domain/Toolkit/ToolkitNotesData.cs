namespace AgentsToolkit.Domain.Toolkit;

/// <summary>What a machine's folder would make of one entry, for a preview.</summary>
public sealed record ToolkitNotesData(string Key, NotHereReason? NotHere, IReadOnlyList<ToolkitNote> Notes);
