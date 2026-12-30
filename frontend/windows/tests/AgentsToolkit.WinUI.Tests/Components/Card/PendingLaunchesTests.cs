using AgentsToolkit.WinUI.Components.Card.Helpers;

namespace AgentsToolkit.WinUI.Tests.Components.Card;

public class PendingLaunchesTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Busy_from_a_started_launch_until_every_launch_settled()
    {
        var launches = PendingLaunches.None.Started("a", Now).Started("b", Now);
        Assert.True(launches.IsBusy);

        launches = launches.Settled("a", Now);
        Assert.True(launches.IsBusy);

        launches = launches.Settled("b", Now);
        Assert.False(launches.IsBusy);
        Assert.False(PendingLaunches.None.IsBusy);
    }

    [Fact]
    public void A_settlement_before_its_launch_s_answer_keeps_the_launch_from_being_waited_on()
    {
        var launches = PendingLaunches.None.Settled("a", Now).Started("a", Now.AddSeconds(1));

        Assert.False(launches.IsBusy);
        Assert.Empty(launches.SettledFirst);
        Assert.True(launches.Started("a", Now.AddSeconds(2)).IsBusy); // remembered once only
    }

    [Fact]
    public void Launches_never_settled_go_after_their_maximum_age()
    {
        var launches = PendingLaunches.None.Started("a", Now).Settled("early", Now);

        Assert.True(launches.Fresh(Now + PendingLaunches.MaxAge - TimeSpan.FromSeconds(1)).IsBusy);
        var later = launches.Fresh(Now + PendingLaunches.MaxAge);
        Assert.False(later.IsBusy);
        Assert.Empty(later.SettledFirst);
        Assert.False(launches.Started("b", Now + PendingLaunches.MaxAge).Pending.ContainsKey("a"));
    }
}
