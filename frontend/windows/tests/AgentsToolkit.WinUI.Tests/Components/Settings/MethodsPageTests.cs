using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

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

    private static readonly AccountRow Work =
        new("work", "Work", "", false, false, new([]), null, "") { Agent = AgentKind.Claude };

    [Fact]
    public void All_subscriptions_check_the_system_terminal_while_no_default_is_chosen()
    {
        var rows = MethodsPage.Rows(Apps, LaunchMethods.None, MethodsPage.AllScope, T, new HashSet<string>(),
            new Dictionary<string, string>(), Nothing, Nothing);

        Assert.Equal([LaunchAppIds.WindowsTerminal, LaunchAppIds.Console, LaunchAppIds.VsCode, "rider"],
            rows.Select(row => row.Id));
        Assert.True(rows[0].IsDefault);
        Assert.Equal(T.MethodSystemTag, rows[0].Tag);
        Assert.StartsWith("system · ", rows[0].Detail);
        Assert.Equal("Console window", rows[1].Name);
        Assert.True(rows[1].NeedsNoPlugin);
        Assert.Equal("1.106.0", rows[2].Version);
        Assert.True(rows[2].HasHelperText);
        Assert.True(rows[3].ShowInstall);
        Assert.False(rows[3].HasHelperText);
        Assert.Equal(T.InstallPlugin, rows[3].InstallText);
    }

    [Fact]
    public void A_subscription_starts_with_default_then_the_apps_and_keeps_a_choice_this_computer_lacks()
    {
        var methods = LaunchMethods.None.WithDefault(LaunchAppIds.VsCode)
            .WithSubscription(AgentKind.Claude, "work", "gone-app");
        var rows = MethodsPage.Rows(Apps, methods, MethodsPage.KeyOf(AgentKind.Claude, "work"), T,
            new HashSet<string>(), new Dictionary<string, string>(), Nothing, Nothing);

        Assert.Equal(MethodsPage.InheritRowId, rows[0].Id);
        Assert.Equal("Default (Visual Studio Code)", rows[0].Name);
        Assert.True(rows[0].IsNone);
        Assert.False(rows[0].IsDefault);
        Assert.Equal("gone-app", rows[^1].Id);
        Assert.True(rows[^1].IsDefault);
        Assert.Single(rows, row => row.IsDefault);
    }

    [Fact]
    public void An_ide_waiting_for_its_restart_shows_the_sign_instead_of_its_plugin_state()
    {
        var apps = Apps with
        {
            Apps = Apps.Apps.Select(app => app.Id == LaunchAppIds.VsCode ? app with { RestartPending = true } : app).ToList()
        };
        var rows = MethodsPage.Rows(apps, LaunchMethods.None, MethodsPage.AllScope, T, new HashSet<string>(),
            new Dictionary<string, string>(), Nothing, Nothing);
        var vsCode = rows.Single(row => row.Id == LaunchAppIds.VsCode);

        Assert.True(vsCode.ShowRestart);
        Assert.False(vsCode.HasHelperText);
        Assert.Equal((T.RestartNeeded, "Restart Visual Studio Code to load the plugin."), (vsCode.RestartText, vsCode.RestartTip));
        Assert.All(rows.Where(row => row.Id != LaunchAppIds.VsCode), row => Assert.False(row.ShowRestart));
    }

    [Fact]
    public void The_select_lists_all_subscriptions_first_then_each_by_its_key()
    {
        var options = MethodsPage.ScopeOptions([Work], T);

        Assert.Equal(MethodsPage.AllScope, options[0].Value);
        Assert.Equal(T.MethodScopeAll, options[0].Text);
        Assert.Equal("claude:work", options[1].Value);
        Assert.Equal("Claude · Work", options[1].Text);
        Assert.Equal((AgentKind.Claude, "work"), MethodsPage.ParseKey("claude:work"));
        Assert.Null(MethodsPage.ParseKey(MethodsPage.AllScope));
        Assert.Null(MethodsPage.ParseKey("nonsense"));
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
}
