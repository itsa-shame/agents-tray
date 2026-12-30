using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Configurations;

namespace AgentsToolkit.Core.Tests.Services.Launch;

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
    public void Tray_variables_are_reserved()
    {
        foreach (var agent in AgentKinds.All)
        foreach (var variable in TrayVariables.For(agent, "/data/codex/work"))
            Assert.True(KnownFlags.IsReservedVariable(variable.Name), variable.Name);

        Assert.Contains(TrayVariables.For(AgentKind.Antigravity, ""),
            variable => variable.Name == "SSH_CONNECTION" && variable.Value == AgentCommand.SshValue);
        // Claude's token variable is cleared, not set, and still kept out of a configuration.
        Assert.DoesNotContain(TrayVariables.For(AgentKind.Claude, ""),
            variable => variable.Name == ClaudeCommand.TokenVariable);
        Assert.True(KnownFlags.IsReservedVariable(ClaudeCommand.TokenVariable));
    }
}