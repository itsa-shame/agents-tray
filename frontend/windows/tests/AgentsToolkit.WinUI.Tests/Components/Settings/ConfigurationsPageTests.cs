using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Configurations;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class ConfigurationsPageTests
{
    private static readonly Texts T = Texts.For(Language.En);
    private static readonly RelayCommand<string?> Nothing = new(_ => { });

    private static readonly AgentLaunchConfigs Configs = AgentLaunchConfigs.None
        .Add(new LaunchConfig("plan", "Plan", [], []))
        .Add(new LaunchConfig("fast", "Fast", [], []))
        .WithDefault("plan");

    private static AccountRow Tile(string id, string name, AgentKind agent)
    {
        return new AccountRow(id, name, "", false, false, new([]), null, "") { Agent = agent };
    }

    private static IReadOnlyList<(string Key, string Name, bool Chosen)> Rows(AgentLaunchConfigs configs, string scope)
    {
        return ConfigurationsPage.Rows(AgentKind.Claude, configs, scope, null, T, Nothing, Nothing, Nothing)
            .Select(row => (row.Key, row.Name, row.IsDefault)).ToList();
    }

    [Fact]
    public void The_scope_lists_the_agents_subscriptions_of_this_computer()
    {
        var options = ConfigurationsPage.ScopeOptions(
            [Tile("main", "Main", AgentKind.Claude), Tile("work", "Work", AgentKind.Claude), Tile("codex", "Codex", AgentKind.Codex)],
            AgentKind.Claude, T);

        Assert.Equal([ConfigurationsPage.AllScope, "main", "work"], options.Select(option => option.Value));
        Assert.Equal(["All subscriptions", "Main", "Work"], options.Select(option => option.Text));
    }

    [Fact]
    public void For_all_subscriptions_the_radio_is_the_agents_default()
    {
        Assert.Equal([("none", "No configuration", false), ("plan", "Plan", true), ("fast", "Fast", false)],
            Rows(Configs, ConfigurationsPage.AllScope));
        Assert.True(Rows(Configs.WithDefault(null), ConfigurationsPage.AllScope)[0].Chosen);
    }

    [Fact]
    public void A_subscription_follows_the_agents_default_until_it_has_its_own()
    {
        Assert.Equal(
            [
                ("inherit", "Agent default (Plan)", true), ("none", "No configuration", false), ("plan", "Plan", false),
                ("fast", "Fast", false)
            ],
            Rows(Configs, "work"));
        Assert.Equal("fast", Rows(Configs.WithSubscription("work", "fast"), "work").Single(row => row.Chosen).Key);
        Assert.Equal("none",
            Rows(Configs.WithSubscription("work", AgentLaunchConfigs.NoneChoice), "work").Single(row => row.Chosen).Key);
    }

    [Fact]
    public void A_choice_goes_to_the_scope_it_was_made_in()
    {
        Assert.Equal("fast", ConfigurationsPage.Choose(Configs, ConfigurationsPage.AllScope, "fast").DefaultId);
        Assert.Null(ConfigurationsPage.Choose(Configs, ConfigurationsPage.AllScope, null).DefaultId);

        var own = ConfigurationsPage.Choose(Configs, "work", "fast");
        Assert.Equal(("plan", "fast"), (own.DefaultId, own.ChoiceOf("work")));
        Assert.Equal(AgentLaunchConfigs.NoneChoice, ConfigurationsPage.Choose(Configs, "work", null).ChoiceOf("work"));
        Assert.Null(ConfigurationsPage.Choose(own, "work", ConfigurationsPage.InheritRowId).ChoiceOf("work"));
    }
}
