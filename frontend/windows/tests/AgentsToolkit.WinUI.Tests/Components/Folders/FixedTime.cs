namespace AgentsToolkit.WinUI.Tests.Components.Folders;

/// <summary>A clock that stands still, in UTC: the times a view model shows are the same on every machine.</summary>
internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }
}
