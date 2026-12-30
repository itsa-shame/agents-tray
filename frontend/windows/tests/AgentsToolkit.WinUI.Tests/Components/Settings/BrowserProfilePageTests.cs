using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class BrowserProfilePageTests
{
    private static readonly Texts T = Texts.For(Language.En);

    private static readonly BrowserInventory Found = new(
    [
        new InstalledBrowser(BrowserKind.Chrome,
        [
            new BrowserProfileInfo("Default", "Personal", false),
            new BrowserProfileInfo("Profile 2", "Work", true)
        ]),
        new InstalledBrowser(BrowserKind.Edge, [new BrowserProfileInfo("Default", "Default", false)])
    ]);

    [Fact]
    public void None_comes_first_then_each_browser_s_profiles_and_claude_s_rows_mark_the_extension()
    {
        var claude = BrowserProfilePage.Options(Found, null, AgentKind.Claude, T);
        var codex = BrowserProfilePage.Options(Found, null, AgentKind.Codex, T);

        Assert.Equal(["", "chrome/Default", "chrome/Profile 2", "edge/Default"], claude.Select(option => option.Value));
        Assert.Equal(
        [
            "None", "Google Chrome · Personal (Default)", "Google Chrome · Work (Profile 2) · Claude in Chrome",
            "Microsoft Edge · Default"
        ], claude.Select(option => option.Text));
        Assert.Equal("Google Chrome · Work (Profile 2)", codex[2].Text);
    }

    [Fact]
    public void A_chosen_profile_the_browser_no_longer_lists_stays_as_an_option()
    {
        var gone = new BrowserProfile(BrowserKind.Chrome, "AgentsToolkit-work");

        var options = BrowserProfilePage.Options(BrowserInventory.None, gone, AgentKind.Claude, T);

        Assert.Equal(["", "chrome/AgentsToolkit-work"], options.Select(option => option.Value));
        Assert.Equal("Google Chrome · AgentsToolkit-work (not found)", options[1].Text);
    }

    [Theory]
    [InlineData("chrome/Profile 2", BrowserKind.Chrome, "Profile 2")]
    [InlineData("edge/Default", BrowserKind.Edge, "Default")]
    public void An_option_s_value_reads_back_as_its_profile(string key, BrowserKind browser, string folder)
    {
        var profile = new BrowserProfile(browser, folder);

        Assert.Equal(profile, BrowserProfilePage.ProfileOf(key));
        Assert.Equal(key, BrowserProfilePage.KeyOf(profile));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("firefox/Default")]
    [InlineData("chrome/../x")]
    [InlineData("chrome")]
    public void None_or_a_value_that_is_not_a_profile_reads_as_none(string? key)
    {
        Assert.Null(BrowserProfilePage.ProfileOf(key));
    }

    [Fact]
    public void The_help_says_what_the_profile_does_for_each_agent()
    {
        Assert.Contains("CLAUDE_CODE_ENABLE_CFC", BrowserProfilePage.Help(AgentKind.Claude, T));
        Assert.StartsWith("The tray only opens this profile.", BrowserProfilePage.Help(AgentKind.Codex, T));
        Assert.Contains("remote debugging", BrowserProfilePage.Help(AgentKind.Antigravity, T));
        Assert.Equal("", BrowserProfilePage.Help(null, T));
    }
}
