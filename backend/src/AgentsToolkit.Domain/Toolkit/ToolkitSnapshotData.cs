namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A machine's folder as a pass reads it: its entries of the toolkit's kinds and its agent's formats.</summary>
public sealed record ToolkitSnapshotData(IReadOnlyList<ToolkitEntryData> Entries, IReadOnlyList<ToolkitFormatData> Formats);
