using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.WinUI.Common.Mvvm;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.Helpers;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Tests.Components.Settings;

public class MethodsPageTests
{
    private static readonly Texts T = Texts.For(Language.En);
    private static readonly RelayCommand<string> Nothing = new(_ => { });

    private static readonly LaunchAppsSnapshot Apps = new(
    [
        new LaunchApp(LaunchAppIds.WindowsTerminal, LaunchAppKind.Terminal, "Windows Terminal", @"C:\wt.exe"),
        new LaunchApp(LaunchAppIds.Console, LaunchAppKind.Terminal, "Console", @"C:\Windows\System32\conhost.exe"),
        new LaunchApp(LaunchAppIds.VsCode, LaunchAppKind.VsCode, "Visual Studio Code", @"C:\Code.exe", null, "1.106.0",
            LaunchHelperState.Installed),
        new LaunchApp("rider", LaunchAppKind.JetBrains, "Rider 2026.3", @"C:\rider64.exe", null, "2026.3",
            LaunchHelperState.Missing)
    ], LaunchAppIds.WindowsTerminal);

    [Fact]
    public void The_system_terminal_is_checked_while_no_default_is_chosen_and_an_ide_without_the_plugin_offers_it()
    {
        var rows = MethodsPage.Rows(Apps, LaunchMethods.None, T, new HashSet<string>(),
            new Dictionary<string, string>(), Nothing, Nothing);

        Assert.True(rows[0].IsDefault);
        Assert.StartsWith("system · ", rows[0].Detail);
        Assert.Equal("Console window", rows[1].Name);
        Assert.False(rows[2].ShowInstall);
        Assert.True(rows[3].ShowInstall);
        Assert.Equal(T.InstallPlugin, rows[3].InstallText);
        Assert.Equal(T.MethodPluginMissing, rows[3].HelperText);
    }

    [Fact]
    public void A_chosen_ide_without_the_plugin_blocks_saving()
    {
        Assert.Null(MethodsPage.BlockedBy(Apps, LaunchMethods.None.WithDefault(LaunchAppIds.VsCode)));
        Assert.Equal("rider", MethodsPage.BlockedBy(Apps, LaunchMethods.None.WithDefault("rider"))?.Id);
        Assert.Equal("rider", MethodsPage.BlockedBy(Apps,
            LaunchMethods.None.WithSubscription(AgentKind.Codex, "team", "rider"))?.Id);
        Assert.Null(MethodsPage.BlockedBy(null, LaunchMethods.None.WithDefault("rider")));
    }

    [Fact]
    public void A_subscription_s_select_carries_its_agent_id_and_choice()
    {
        var tile = new AccountRow("work", "Work", "", false, false, new([]), null, "") { Agent = AgentKind.Claude };
        var rows = MethodsPage.SubscriptionRows([tile], Apps,
            LaunchMethods.None.WithSubscription(AgentKind.Claude, "work", "gone-app"), T, Nothing);

        var row = Assert.Single(rows);
        Assert.Equal("claude:work", row.Key);
        Assert.Equal("Default (Windows Terminal)", row.Options[0].Text);
        Assert.Equal("Rider 2026.3 (plugin needed)", row.Options[4].Text);
        Assert.Equal("gone-app", row.Options[^1].Text);
        Assert.Equal((AgentKind.Claude, "work", (string?)"gone-app"),
            MethodsPage.ParseChoice((string)row.Selected));
        Assert.Equal((AgentKind.Claude, "work", (string?)null), MethodsPage.ParseChoice((string)row.Options[0].Value));
        Assert.Null(MethodsPage.ParseChoice("nonsense"));
    }
}
