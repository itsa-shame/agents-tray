using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Tests.Launch;

public class LaunchPresetsTests
{
    private static readonly LaunchConfig Plan = new("plan", "Plan", [new LaunchArgument("--permission-mode", "plan")],
        []);

    private static readonly LaunchConfig Review = new("review", "Review", [new LaunchArgument("--effort", "high")], []);

    [Fact]
    public void Every_preset_passes_the_checks_and_has_a_unique_id_and_name()
    {
        foreach (var agent in AgentKinds.All)
        {
            var presets = LaunchPresets.For(agent);
            Assert.NotEmpty(presets);
            Assert.All(presets, preset => Assert.Empty(LaunchConfigRules.Check(agent, preset, presets)));
            Assert.Equal(presets.Count, presets.Select(preset => preset.Id).Distinct().Count());
            Assert.All(presets, preset => Assert.True(LaunchConfigs.IsId(preset.Id)));
        }

        Assert.All(AgentKinds.All, agent => Assert.Null(LaunchPresets.All.For(agent).DefaultId));
    }

    [Fact]
    public void A_subscription_follows_the_agent_default_until_it_chooses_its_own_or_none()
    {
        var configs = AgentLaunchConfigs.None.Add(Plan).Add(Review).WithDefault("plan");

        Assert.Equal(Plan, configs.ForSubscription("work"));
        Assert.Equal(Review, configs.WithSubscription("work", "review").ForSubscription("work"));
        Assert.Null(configs.WithSubscription("work", AgentLaunchConfigs.NoneChoice).ForSubscription("work"));
        Assert.Equal(Plan,
            configs.WithSubscription("work", "review").WithSubscription("work", null).ForSubscription("work"));
        Assert.Null(configs.WithSubscription("work", "gone").ChoiceOf("work"));
    }

    [Fact]
    public void Removing_a_configuration_sends_its_subscriptions_back_to_the_default()
    {
        var configs = AgentLaunchConfigs.None.Add(Plan).Add(Review).WithDefault("plan")
            .WithSubscription("work", "review");

        var removed = configs.Remove("review");

        Assert.Null(removed.ChoiceOf("work"));
        Assert.Equal(Plan, removed.ForSubscription("work"));
    }

    [Fact]
    public void A_new_user_gets_the_presets_and_an_agent_emptied_by_the_user_stays_empty()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        var store = new AppConfigStore(path);
        var defaults = AppConfig.Defaults(dir.Path);

        Assert.Equal(LaunchPresets.For(AgentKind.Codex), store.Load(defaults).LaunchConfigs.For(AgentKind.Codex).Items);

        var emptied = defaults.LaunchConfigs.With(AgentKind.Codex, AgentLaunchConfigs.None);
        store.Save(defaults with { LaunchConfigs = emptied });
        var loaded = store.Load(defaults).LaunchConfigs;

        Assert.Empty(loaded.For(AgentKind.Codex).Items);
        Assert.Equal(LaunchPresets.For(AgentKind.Claude), loaded.For(AgentKind.Claude).Items);
    }

    [Fact]
    public void Subscription_choices_are_saved_and_bad_ones_dropped()
    {
        using var dir = new TempDir();
        var path = dir.Combine("config.json");
        var store = new AppConfigStore(path);
        var defaults = AppConfig.Defaults(dir.Path);
        var claude = AgentLaunchConfigs.None.Add(Plan).Add(Review).WithSubscription("work", "review")
            .WithSubscription("main", AgentLaunchConfigs.NoneChoice);

        store.Save(defaults with { LaunchConfigs = defaults.LaunchConfigs.With(AgentKind.Claude, claude) });

        Assert.Equal(claude, store.Load(defaults).LaunchConfigs.For(AgentKind.Claude));
        Assert.Contains("\"subscriptions\"", File.ReadAllText(path));

        File.WriteAllText(path, """
                                {"launchConfigs": {"claude": {"items": [{"id": "plan", "name": "Plan"}], "subscriptions": {"work": "gone", "bad id": "plan", "x": 1, "main": "plan"}}}}
                                """);
        var choices = store.Load(defaults).LaunchConfigs.For(AgentKind.Claude).Subscriptions;
        Assert.Equal(new Dictionary<string, string> { ["main"] = "plan" }, choices);
    }

    [Fact]
    public void Tray_variables_are_reserved_and_explained_in_both_languages()
    {
        foreach (var agent in AgentKinds.All)
        foreach (var variable in TrayVariables.For(agent, "/data/codex/work"))
        {
            Assert.True(KnownFlags.IsReservedVariable(variable.Name), variable.Name);
            Assert.All(LanguageCodes.All,
                language => Assert.False(string.IsNullOrWhiteSpace(Texts.For(language).TrayVariableHelp(variable))));
        }

        Assert.Contains(TrayVariables.For(AgentKind.Antigravity, ""),
            variable => variable.Name == "SSH_CONNECTION" && variable.Value == AgentCommand.SshValue);
        Assert.True(TrayVariables.For(AgentKind.Claude, "")
            .Single(variable => variable.Name == ClaudeCommand.TokenVariable).IsSecret);
    }
}