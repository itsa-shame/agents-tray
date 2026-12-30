namespace AgentsToolkit.Domain.Toolkit;

/// <summary>What a machine's folder did with one asked entry, as it travels back.</summary>
public sealed record ToolkitOutcomeData(string Key, ToolkitApplyResult Result)
{
    /// <summary>For a written entry: its hash as the folder holds it now.</summary>
    public string? NativeHash { get; init; }

    public NotHereReason? NotHere { get; init; }

    public string? Error { get; init; }
}
