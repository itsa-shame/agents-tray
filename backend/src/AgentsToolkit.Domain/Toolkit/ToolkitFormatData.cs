namespace AgentsToolkit.Domain.Toolkit;

/// <summary>A kind the folder's agent keeps, with the format of its entries' own texts (null when they have none).</summary>
public sealed record ToolkitFormatData(ToolkitKind Kind, string? Format);
