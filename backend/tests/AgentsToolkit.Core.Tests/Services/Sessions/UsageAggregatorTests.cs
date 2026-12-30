using AgentsToolkit.Core.Services.Sessions.Usage;
using AgentsToolkit.Core.Services.StatusLine.Models;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class UsageAggregatorTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static StatusRecord Record(string account, DateTimeOffset observed, RateWindow? fiveHour,
        RateWindow? sevenDay)
    {
        return new StatusRecord("s" + observed.ToUnixTimeSeconds(), account, null, null, null, null, fiveHour, sevenDay,
            observed,
            null);
    }

    [Fact]
    public void Takes_the_latest_window_per_account()
    {
        var records = new[]
        {
            Record("main", Now.AddMinutes(-30), new RateWindow(10, Now.AddHours(1)),
                new RateWindow(40, Now.AddDays(2))),
            Record("main", Now.AddMinutes(-5), new RateWindow(25, Now.AddHours(1)), null),
            Record("work", Now.AddMinutes(-1), new RateWindow(70, Now.AddHours(3)), new RateWindow(90, Now.AddDays(1)))
        };

        var usage = UsageAggregator.Latest(records, Now);

        Assert.Equal(25, usage["main"].FiveHour!.Percent);
        Assert.Equal(40, usage["main"].SevenDay!.Percent);
        Assert.Equal(Now.AddMinutes(-5), usage["main"].ObservedAt);
        Assert.Equal(90, usage["work"].SevenDay!.Percent);
        Assert.Equal(Now.AddHours(3), usage["work"].FiveHour!.ResetsAt);
    }

    [Fact]
    public void A_window_past_its_reset_time_counts_as_reset()
    {
        var records = new[] { Record("main", Now.AddHours(-6), new RateWindow(95, Now.AddHours(-1)), null) };

        var window = UsageAggregator.Latest(records, Now)["main"].FiveHour!;

        Assert.True(window.IsReset);
        Assert.Equal(0, window.Percent);
        Assert.Null(window.ResetsAt);
    }

    [Fact]
    public void Records_without_limits_are_ignored()
    {
        var records = new[] { Record("main", Now, null, null) };
        Assert.Empty(UsageAggregator.Latest(records, Now));
    }
}