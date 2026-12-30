namespace AgentsToolkit.Domain.Memory;

/// <summary>What an import of the agents' own notes did.</summary>
/// <param name="Written">Pages written into the store.</param>
/// <param name="Unchanged">Notes left alone: imported before, and the same since.</param>
/// <param name="Failed">Notes the store did not take.</param>
public sealed record MemoryImportResult(int Written, int Unchanged, int Failed)
{
    /// <summary>What the store said about the first note it did not take; null when it took all.</summary>
    public string? Error { get; init; }
}
