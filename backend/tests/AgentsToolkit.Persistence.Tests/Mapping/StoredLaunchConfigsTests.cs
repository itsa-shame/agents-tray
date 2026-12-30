using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Tests.Mapping;

/// <summary>Launch configurations, the presets and the subscriptions' choices as the database keeps them.</summary>
public class StoredLaunchConfigsTests
{
    private static readonly LaunchConfig Plan = new("plan", "Plan",
        [new LaunchArgument("--permission-mode", "plan"), new LaunchArgument("--verbose", null)],
        [new EnvVariable("MAX_THINKING_TOKENS", "8000")]);

    private static readonly LaunchConfig Review = new("review", "Review", [new LaunchArgument("--effort", "high")], []);

    [Fact]
    public void Configurations_read_back_as_saved_and_an_agent_not_listed_gets_the_presets()
    {
        using var dir = new TempDir();
        var defaults = AppConfig.Defaults(dir.Path);
        var configs = LaunchConfigs.None.With(AgentKind.Claude, AgentLaunchConfigs.None.Add(Plan).WithDefault("plan"));

        var loaded = StoredSettings.RoundTrip(defaults with { LaunchConfigs = configs }, defaults).LaunchConfigs;

        Assert.Equal(configs.For(AgentKind.Claude), loaded.For(AgentKind.Claude));
        Assert.Equal(LaunchPresets.For(AgentKind.Codex), loaded.For(AgentKind.Codex).Items);
    }

    [Fact]
    public void A_new_user_gets_the_presets_and_an_agent_emptied_by_the_user_stays_empty()
    {
        using var db = new TestDatabase();
        var defaults = AppConfig.Defaults(db.Dir.Path);

        Assert.Equal(LaunchPresets.For(AgentKind.Codex),
            AppStorage.ReadConfig(db.Factory, defaults).LaunchConfigs.For(AgentKind.Codex).Items);

        var emptied = defaults.LaunchConfigs.With(AgentKind.Codex, AgentLaunchConfigs.None);
        var loaded = StoredSettings.RoundTrip(defaults with { LaunchConfigs = emptied }, defaults).LaunchConfigs;

        Assert.Empty(loaded.For(AgentKind.Codex).Items);
        Assert.Equal(LaunchPresets.For(AgentKind.Claude), loaded.For(AgentKind.Claude).Items);
    }

    [Fact]
    public void Subscription_choices_read_back_as_saved()
    {
        using var dir = new TempDir();
        var defaults = AppConfig.Defaults(dir.Path);
        var claude = AgentLaunchConfigs.None.Add(Plan).Add(Review).WithSubscription("work", "review")
            .WithSubscription("main", AgentLaunchConfigs.NoneChoice);

        var stored = StoredSettings.RoundTrip(
            defaults with { LaunchConfigs = defaults.LaunchConfigs.With(AgentKind.Claude, claude) }, defaults);

        Assert.Equal(claude, stored.LaunchConfigs.For(AgentKind.Claude));
    }
}
