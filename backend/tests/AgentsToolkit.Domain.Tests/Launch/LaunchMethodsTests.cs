using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Domain.Tests.Launch;

public class LaunchMethodsTests
{
    [Fact]
    public void A_subscription_follows_the_default_until_it_has_its_own()
    {
        var methods = LaunchMethods.None.WithDefault("wezterm");

        Assert.Equal("wezterm", methods.ForSubscription(AgentKind.Claude, "work"));
        Assert.Null(methods.ChoiceOf(AgentKind.Claude, "work"));

        var own = methods.WithSubscription(AgentKind.Claude, "work", "rider");

        Assert.Equal("rider", own.ForSubscription(AgentKind.Claude, "work"));
        Assert.Equal("wezterm", own.ForSubscription(AgentKind.Codex, "work"));
        Assert.Equal("wezterm", own.WithSubscription(AgentKind.Claude, "work", null).ForSubscription(AgentKind.Claude, "work"));
    }

    [Fact]
    public void No_default_is_the_system_terminal()
    {
        Assert.Null(LaunchMethods.None.ForSubscription(AgentKind.Claude, "main"));
        Assert.Null(LaunchMethods.None.WithDefault("Not A Code").DefaultId);
        Assert.Equal(LaunchAppIds.WindowsTerminal, new LaunchAppsSnapshot([], LaunchAppIds.WindowsTerminal).Resolve(null));
    }

    [Theory]
    [InlineData("vscode", true)]
    [InlineData("jetbrains-ab", true)]
    [InlineData("xfce4-terminal", true)]
    [InlineData("VSCode", false)]
    [InlineData("-x", false)]
    [InlineData("a--b", false)]
    [InlineData("", false)]
    public void Codes_are_lower_case_words_joined_by_dashes(string id, bool valid)
    {
        Assert.Equal(valid, LaunchAppIds.IsId(id));
    }

    [Theory]
    [InlineData("RD", "rider")]
    [InlineData("iu", "idea")]
    [InlineData("WS", "webstorm")]
    [InlineData("XY", "jetbrains-xy")]
    [InlineData("", null)]
    [InlineData("R D", null)]
    public void A_jetbrains_ide_s_code_comes_from_its_product_code(string productCode, string? id)
    {
        Assert.Equal(id, LaunchAppIds.JetBrains(productCode));
    }

    [Fact]
    public void Bad_choices_are_dropped_and_equal_ones_compare_equal()
    {
        var read = LaunchMethods.Of("kitty",
        [
            new LaunchMethodChoice(AgentKind.Claude, "work", "vscode"),
            new LaunchMethodChoice(AgentKind.Codex, "team", "Bad Code"),
            new LaunchMethodChoice(AgentKind.Codex, "not an id!", "rider")
        ]);

        Assert.Equal(LaunchMethods.None.WithDefault("kitty").WithSubscription(AgentKind.Claude, "work", "vscode"), read);
        Assert.Single(read.Choices);
    }

    [Fact]
    public void The_draft_saves_the_methods_only_when_they_differ()
    {
        var config = AppConfig.Defaults("/home/user");
        var methods = LaunchMethods.None.WithDefault("vscode");

        Assert.Null(new SettingsDraft(Methods: LaunchMethods.None).Against(config, null).Methods);
        Assert.Equal(methods, new SettingsDraft(Methods: methods).Against(config, null).Methods);
        Assert.Equal(methods, new SettingsDraft(Methods: methods).ApplyTo(config).LaunchMethods);
    }
}
