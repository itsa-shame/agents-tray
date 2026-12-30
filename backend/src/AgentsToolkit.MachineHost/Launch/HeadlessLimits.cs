namespace AgentsToolkit.MachineHost.Launch;

/// <summary>What keeps agents from spending a subscription in headless runs without end.</summary>
public sealed record HeadlessLimits
{
    public int AtOnce { get; init; } = 3;

    public int InWindow { get; init; } = 20;

    public TimeSpan Window { get; init; } = TimeSpan.FromHours(1);

    /// <summary>How long one run may take.</summary>
    public TimeSpan Time { get; init; } = TimeSpan.FromHours(1);

    /// <summary>How long the answer of an ended run can be fetched.</summary>
    public TimeSpan Kept { get; init; } = TimeSpan.FromHours(6);
}
