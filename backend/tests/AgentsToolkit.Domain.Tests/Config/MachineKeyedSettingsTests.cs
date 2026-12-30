using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Domain.Tests.Config;

/// <summary>The local user's choices about a server's subscriptions and sessions (R4): keyed by machine and id.</summary>
public sealed class MachineKeyedSettingsTests
{
    private const string Session = "11111111-2222-4333-8444-555555555555";

    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Fact]
    public void A_pin_of_a_server_s_session_and_one_of_this_computer_s_with_the_same_id_are_two_pins()
    {
        var local = new RecentSession(Session, "Fix", "/home/user/site", Now);
        var remote = local with { MachineId = "build" };

        var pins = PinnedSessions.None.Pin(local.ToPinnedSession()).Pin(remote.ToPinnedSession());

        Assert.Equal(2, pins.Items.Count);
        Assert.True(pins.Contains(Session));
        Assert.True(pins.Contains("build", Session));
        Assert.False(pins.Contains("lab", Session));
        Assert.Equal("build/" + Session, pins.Items[0].Key);
        Assert.Equal("build", RecentSession.From(pins.Items[0]).MachineId);
        Assert.False(pins.Unpin("build", Session).Contains("build", Session));
        Assert.True(pins.Unpin("build", Session).Contains(Session));
        Assert.Single(pins.WithoutMachine("build").Items);
    }

    [Fact]
    public void A_server_s_subscription_has_its_own_launch_method_and_tile_look_by_its_key()
    {
        var methods = LaunchMethods.None.WithSubscription(AgentKind.Claude, "main", "kitty")
            .WithSubscription(AgentKind.Claude, "build/main", "foot")
            .WithSubscription(AgentKind.Claude, "not a key", "foot");
        var looks = TileLooks.None.With("main", new TileLook(true))
            .With("build/main", new TileLook(Color: TileColor.Blue));

        Assert.Equal("kitty", methods.ForSubscription(AgentKind.Claude, "main"));
        Assert.Equal("foot", methods.ForSubscription(AgentKind.Claude, "build/main"));
        Assert.Equal(2, methods.Subscriptions.Count);
        Assert.Single(methods.WithoutMachine("build").Subscriptions);
        Assert.True(looks.IsHidden("main"));
        Assert.False(looks.IsHidden("build/main"));
        Assert.Equal(TileColor.Blue, looks.For("build/main").Color);
        Assert.Equal(new AccountTileLook("main", new TileLook(Color: TileColor.Blue)) { MachineId = "build" },
            AccountTileLook.Of("build/main", new TileLook(Color: TileColor.Blue)));
    }
}
