using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Tests.Accounts;

/// <summary>A subscription named across machines (protocol 4): this computer's by its id, a server's with its machine.</summary>
public sealed class SubscriptionKeysTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Theory]
    [InlineData(null, "main", "main")]
    [InlineData("local", "work", "work")]
    [InlineData("build-server", "main", "build-server/main")]
    public void A_key_is_the_id_here_and_the_machine_then_the_id_on_a_server(string? machine, string id, string key)
    {
        Assert.Equal(key, SubscriptionKeys.Of(machine, id));
        Assert.Equal(new SubscriptionKey(machine is "local" ? null : machine, id), SubscriptionKeys.Split(key));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Main")]
    [InlineData("/main")]
    [InlineData("build/")]
    [InlineData("local/main")]
    [InlineData("a/b/c")]
    public void What_is_not_a_key_splits_into_nothing(string? text)
    {
        Assert.Null(SubscriptionKeys.Split(text));
        Assert.False(SubscriptionKeys.IsKey(text));
    }

    [Fact]
    public void A_key_says_which_machine_it_is_on()
    {
        Assert.True(SubscriptionKeys.IsOn("main", null));
        Assert.True(SubscriptionKeys.IsOn("main", "local"));
        Assert.False(SubscriptionKeys.IsOn("main", "build"));
        Assert.True(SubscriptionKeys.IsOn("build/main", "build"));
        Assert.False(SubscriptionKeys.IsOn("build/main", "lab"));
    }

    [Fact]
    public void Two_machines_with_a_main_subscription_are_told_apart_and_the_local_one_is_the_main()
    {
        var state = AccountsState.Initial(Now)
            .WithServer("build", [Account.Main(Now), new Account("work", "Work", false, null, Now)])
            .WithServer("lab", [Account.Main(Now)]);

        Assert.Equal(["main", "codex", "antigravity", "build/main", "build/work", "lab/main"],
            state.Accounts.Select(account => account.Key));
        Assert.Null(state.Find("main")!.MachineId);
        Assert.Null(state.Find("work"));
        Assert.Equal("build", state.Find("build", "work")!.MachineId);
        Assert.Equal("lab/main", state.FindKey("lab/main")!.Key);
        Assert.Null(state.MainOf(AgentKind.Claude).MachineId);
        Assert.Equal(3, state.Of(AgentKind.Claude).Count(account => account.IsMain));
    }

    [Fact]
    public void A_server_s_subscription_is_a_default_while_it_is_listed_else_this_computer_s_main_is()
    {
        var local = AccountsState.Initial(Now);
        var labWork = new Account("work", "Work", false, null, Now) { MachineId = "lab" };

        var chosen = local.SetDefaultTo(labWork).Value!;

        Assert.Equal("lab/work", chosen.DefaultAccountId);
        Assert.Equal(AccountsState.MainId, chosen.Default.Key);
        Assert.Equal("lab/work", chosen.WithServer("lab", [labWork with { MachineId = null }]).Default.Key);
        Assert.Equal(AccountsState.MainId, chosen.WithoutDefaultsOn("lab").DefaultAccountId);
        Assert.Equal("lab/work", chosen.WithoutDefaultsOn("build").DefaultAccountId);
    }

    [Fact]
    public void Changes_of_this_computer_s_subscriptions_leave_a_server_s_of_the_same_id_alone()
    {
        var merged = AccountsState.Initial(Now)
            .AddWithFolder(AgentKind.Codex, "Team", Now).Value!
            .WithServer("build", [new Account("team", "Team", false, null, Now) { Agent = AgentKind.Codex }]);

        var renamed = merged.Rename("team", "Crew").Value!;
        var removed = merged.Remove("team").Value!;

        Assert.Equal("Crew", renamed.Find("team")!.Name);
        Assert.Equal("Team", renamed.Find("build", "team")!.Name);
        Assert.Null(removed.Find("team"));
        Assert.NotNull(removed.Find("build", "team"));
    }
}
