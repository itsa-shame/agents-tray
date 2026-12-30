namespace AgentsToolkit.Domain.Toolkit;

/// <summary>An entry a recorded change of the set touched.</summary>
public sealed record ToolkitHistoryEntryInfo(ToolkitKind Kind, string Name, ToolkitHistoryChange Change)
{
    /// <summary>The ids of the folders the change came from; empty when the user made it.</summary>
    public IReadOnlyList<string> Origins { get; init; } = [];
}
