using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Settings.Helpers;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class SubscriptionRulesTests
{
    private const string Server = "build-box";

    private static readonly DateTimeOffset Now = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);

    private static readonly AccountRow LocalCodex =
        new("codex", "Main", "", false, false, ValueList<LimitRow>.Empty, null, "") { Agent = AgentKind.Codex };

    private static readonly AccountRow ServerCodex = LocalCodex with { MachineId = Server };

    [Fact]
    public void A_server_s_agent_is_signed_in_only_when_the_server_s_scan_says_so_whatever_its_main_tile()
    {
        Assert.False(SubscriptionRules.IsSignedIn(AgentKind.Codex, Server, [], Scan(), [ServerCodex]));
        Assert.True(SubscriptionRules.IsSignedIn(AgentKind.Codex, Server, [], Scan(AgentKind.Codex), [ServerCodex]));
        Assert.False(SubscriptionRules.IsSignedIn(AgentKind.Codex, Server, [AgentKind.Codex], Scan(), [LocalCodex]));
        Assert.False(SubscriptionRules.IsSignedIn(AgentKind.Antigravity, Server, [], null, []));
    }

    [Fact]
    public void This_computer_keeps_its_rule_its_scan_or_the_main_subscription_s_tile()
    {
        Assert.True(SubscriptionRules.IsSignedIn(AgentKind.Codex, null, [AgentKind.Codex], null, []));
        Assert.True(SubscriptionRules.IsSignedIn(AgentKind.Codex, null, [], null, [LocalCodex]));
        Assert.False(SubscriptionRules.IsSignedIn(AgentKind.Codex, null, [], Scan(AgentKind.Codex), [ServerCodex]));
    }

    [Fact]
    public void Claude_is_always_signed_in_here_and_on_a_server()
    {
        Assert.True(SubscriptionRules.IsSignedIn(AgentKind.Claude, null, [], null, []));
        Assert.True(SubscriptionRules.IsSignedIn(AgentKind.Claude, Server, [], null, []));
    }

    private static SessionsSnapshot Scan(params AgentKind[] signedInThere)
    {
        return new SessionsSnapshot([], null, new Dictionary<string, AccountUsage>(), null, [], [], false, Now)
        {
            Servers = [new ServerScan(Server, Now) { Installed = [AgentKind.Claude, AgentKind.Codex], SignedIn = signedInThere }]
        };
    }
}
