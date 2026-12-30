namespace AgentsToolkit.Core.Tests.Services.Toolkit.History;

/// <summary>A clock the history's tests move by hand.</summary>
public sealed class JournalClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 1, 9, 30, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow()
    {
        return Now;
    }
}
