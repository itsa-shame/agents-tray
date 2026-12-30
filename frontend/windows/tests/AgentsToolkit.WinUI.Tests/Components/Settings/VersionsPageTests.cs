using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class VersionsPageTests
{
    private const string NativeExe = "/home/user/.local/bin/claude";
    private const string NpmExe = "/usr/local/bin/claude";

    private static readonly Texts T = Texts.For(Language.En);

    private static readonly IAgentInstallation ClaudeInstallation = AgentsService.Default().Claude.Installation;

    private static readonly AgentInstall Native = new(AgentKind.Claude, InstallMethod.Native, NativeExe, "2.1.332")
        { KeptVersions = ["2.1.332", "2.1.331"] };

    private static readonly AgentInstall Npm = new(AgentKind.Claude, InstallMethod.Npm, NpmExe, "2.1.300")
        { PackageId = "@anthropic-ai/claude-code" };

    private static readonly AgentInstall Brew =
        new(AgentKind.Claude, InstallMethod.Homebrew, "/opt/homebrew/bin/claude", "2.1.326")
            { PackageId = "claude-code" };

    private static readonly AgentInstalls Both = new(AgentKind.Claude, [Native, Npm], NpmExe);

    private static readonly AgentFeed Feed = new(AgentKind.Claude,
        new VersionList(["2.1.332", "2.1.330", "2.1.326"], "2.1.332", "2.1.326"),
        new DateTimeOffset(2026, 11, 28, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Rows_mark_the_tray_s_install_and_the_one_on_path()
    {
        var page = VersionsPage.Build(Input());

        Assert.Equal(
            [
                new InstallLine(NativeExe, "native installer", "2.1.332", true, false, true),
                new InstallLine(NpmExe, "npm", "2.1.300", false, true, false)
            ],
            page.Lines);
    }

    [Fact]
    public void A_drafted_install_takes_the_radio_and_a_selected_row_takes_the_switch()
    {
        var page = VersionsPage.Build(Input() with { DraftInstall = NpmExe, SwitchInstall = NativeExe });

        Assert.Equal(Npm, page.Tray);
        Assert.Equal(Native, page.Selected);
        Assert.Equal([false, true], page.Lines.Select(line => line.IsTray));
    }

    [Fact]
    public void Versions_join_the_feed_and_the_disk_and_say_which_is_installed()
    {
        var page = VersionsPage.Build(Input());

        Assert.Equal(["2.1.332 (installed)", "2.1.331 (on disk)", "2.1.330", "2.1.326"],
            page.Choices.Select(choice => choice.Text));
        Assert.Equal("2.1.332", page.Target);
        Assert.False(page.View.CanSwitch);
        Assert.Equal("latest 2.1.332 · stable 2.1.326 · checked " + Feed.FetchedAt.ToLocalTime().ToString("HH:mm"),
            page.View.FeedStatus);
    }

    [Fact]
    public void Picking_another_version_shows_the_command_and_warns_while_updates_are_on()
    {
        var page = VersionsPage.Build(Input() with { Target = "2.1.330" });

        Assert.True(page.View.CanSwitch);
        Assert.Equal($"Opens a terminal running: {NativeExe} install 2.1.330", page.View.SwitchHelp);
        Assert.True(page.View.ShowStillUpdating);
        Assert.False(VersionsPage.Build(Input() with { Target = "2.1.330", DraftFreeze = true }).View
            .ShowStillUpdating);
    }

    [Fact]
    public void An_install_that_cannot_switch_says_why_even_on_its_own_version()
    {
        var page = VersionsPage.Build(Input() with { Installs = new AgentInstalls(AgentKind.Claude, [Brew], null) });

        Assert.False(page.View.CanSwitch);
        Assert.StartsWith("Homebrew keeps only the newest version", page.View.SwitchHelp);
        Assert.Equal("Homebrew updates this install only when you run it.", page.View.UpdatesNote);
    }

    [Fact]
    public void A_frozen_agent_that_moved_on_offers_to_go_back_or_keep_the_new_version()
    {
        var frozen = new FreezeState(true, ["/home/user/.claude/settings.json"]);

        var page = VersionsPage.Build(Input() with { Freeze = frozen, Saved = new AgentVersionPref(null, "2.1.330") });

        Assert.Equal("Frozen at 2.1.330, but 2.1.332 is installed now.", page.View.DriftText);
        Assert.Equal(("Switch back to 2.1.330", "Keep 2.1.332", true),
            (page.View.SwitchBackText, page.View.KeepText, page.View.CanSwitchBack));
        Assert.True(page.View.FreezeChecked);
        Assert.Contains("DISABLE_AUTOUPDATER=1", page.View.FreezeHelp);
    }

    [Fact]
    public void Feed_loading_and_errors_are_said()
    {
        Assert.Equal("Loading the versions…",
            VersionsPage.Build(Input() with { Feed = new FeedView(null, true, null) }).View.FeedStatus);
        var failed = VersionsPage.Build(Input() with { Feed = new FeedView(null, false, "offline") }).View;
        Assert.Equal(("Could not load the versions: offline", true), (failed.FeedStatus, failed.IsFeedError));
    }

    [Fact]
    public void Codex_says_it_never_updates_itself_and_names_its_daemon()
    {
        var npm = new AgentInstall(AgentKind.Codex, InstallMethod.Npm, "/usr/local/bin/codex", "0.171.0")
            { PackageId = "@openai/codex" };
        var installs = new AgentInstalls(AgentKind.Codex, [npm], null) { DaemonVersion = "0.172.0" };

        var page = VersionsPage.Build(Input() with
        {
            Agent = AgentKind.Codex, Installs = installs, Feed = FeedView.None
        });

        Assert.Equal("This install never updates itself. App-server daemon 0.172.0", page.View.UpdatesNote);
        Assert.Equal("", page.View.FeedStatus);
    }

    [Fact]
    public void Codex_freeze_counts_its_folders_and_keeps_every_file_for_the_tip()
    {
        var npm = new AgentInstall(AgentKind.Codex, InstallMethod.Npm, "/usr/local/bin/codex", "0.171.0")
            { PackageId = "@openai/codex" };
        string[] places =
        [
            "/home/user/.codex/config.toml", "/home/user/.codex/app-server-daemon/settings.json",
            "/data/codex/work/config.toml"
        ];

        var page = VersionsPage.Build(Input() with
        {
            Agent = AgentKind.Codex, Installs = new AgentInstalls(AgentKind.Codex, [npm], null),
            Freeze = new FreezeState(false, places)
        });

        Assert.Equal(
            "Turns off the update check in config.toml of every Codex folder (2) and the app-server daemon's own updater.",
            page.View.FreezeHelp);
        Assert.Equal(string.Join(Environment.NewLine, places), page.View.FreezePlaces);
    }

    [Fact]
    public void Nothing_installed_is_an_empty_page()
    {
        var page = VersionsPage.Build(Input() with
        {
            Installs = AgentInstalls.None(AgentKind.Claude), Freeze = new FreezeState(false, [])
        });

        Assert.Empty(page.Lines);
        Assert.Empty(page.Choices);
        Assert.False(page.View.HasInstalls);
        Assert.False(page.View.CanFreeze);
    }

    [Fact]
    public void An_agent_without_installs_offers_its_install_methods_its_own_first()
    {
        var page = VersionsPage.Build(NotInstalled());

        Assert.Equal(
            [
                new InstallOption(InstallMethod.Native, "native installer (recommended)"),
                new InstallOption(InstallMethod.Npm, "npm"),
                new InstallOption(InstallMethod.Homebrew, "Homebrew")
            ],
            page.InstallOptions);
        Assert.Equal(InstallMethod.Native, page.InstallMethod);
        Assert.True(page.View.CanInstall);
        Assert.Equal("Opens a terminal running: /bin/sh -c 'curl -fsSL https://claude.ai/install.sh | bash'",
            page.View.InstallHelp);
        Assert.False(page.View.HasInstalls);
    }

    [Fact]
    public void A_picked_method_without_its_tool_cannot_install_and_says_why()
    {
        var page = VersionsPage.Build(NotInstalled() with { InstallChoice = InstallMethod.Homebrew });

        Assert.Equal(InstallMethod.Homebrew, page.InstallMethod);
        Assert.False(page.View.CanInstall);
        Assert.Contains("brew", page.View.InstallHelp, StringComparison.Ordinal);
    }

    [Fact]
    public void An_agent_with_an_install_offers_no_install()
    {
        var page = VersionsPage.Build(Input() with
        {
            InstallMethods = InstallPlans.Methods(ClaudeInstallation, HostOs.MacOS),
            InstallPlan = method => InstallPlans.For(ClaudeInstallation, method, HostOs.MacOS, _ => "/usr/bin/tool")
        });

        Assert.Empty(page.InstallOptions);
        Assert.Null(page.InstallMethod);
        Assert.False(page.View.CanInstall);
        Assert.False(page.View.HasInstallHelp);
    }

    [Fact]
    public void The_selected_install_says_what_uninstalling_it_does()
    {
        SwitchPlan Plan(AgentInstall install)
        {
            return install.Method switch
            {
                InstallMethod.Native => new SwitchPlan.RemoveFiles([NativeExe, "/home/user/.local/share/claude"]),
                InstallMethod.Npm => new SwitchPlan.Run(ProcessStartSpec.Of("/usr/bin/npm", "uninstall", "--global",
                    "@anthropic-ai/claude-code")),
                _ => new SwitchPlan.Unsupported(SwitchBlock.SystemPackage)
            };
        }

        var native = VersionsPage.Build(Input() with { UninstallPlan = Plan }).View;
        var npm = VersionsPage.Build(Input() with { UninstallPlan = Plan, SwitchInstall = NpmExe }).View;
        var system = VersionsPage.Build(Input() with
        {
            UninstallPlan = Plan,
            Installs = new AgentInstalls(AgentKind.Claude,
                [new AgentInstall(AgentKind.Claude, InstallMethod.SystemPackage, "/usr/bin/claude", "2.1.300")], null)
        }).View;

        Assert.True(native.CanUninstall);
        Assert.Equal(
            "Uninstalling the selected install removes: /home/user/.local/bin/claude, /home/user/.local/share/claude",
            native.UninstallHelp);
        Assert.Equal(
            "Uninstalling the selected install opens a terminal running: /usr/bin/npm uninstall --global @anthropic-ai/claude-code",
            npm.UninstallHelp);
        Assert.False(system.CanUninstall);
        Assert.Contains("package manager", system.UninstallHelp, StringComparison.Ordinal);
    }

    /// <summary>Claude on macOS with curl, bash and npm found, but no Homebrew.</summary>
    private static VersionsPageInput NotInstalled()
    {
        return Input() with
        {
            Installs = new AgentInstalls(AgentKind.Claude, [], null),
            InstallMethods = InstallPlans.Methods(ClaudeInstallation, HostOs.MacOS),
            InstallPlan = method => InstallPlans.For(ClaudeInstallation, method, HostOs.MacOS,
                tool => tool is "brew" ? null : tool is "bash" or "sh" ? $"/bin/{tool}" : $"/usr/bin/{tool}")
        };
    }

    private static VersionsPageInput Input()
    {
        return new VersionsPageInput(
            AgentKind.Claude, Both, new FreezeState(false, ["/home/user/.claude/settings.json"]), AgentVersionPref.None,
            null, null, null, null,
            new FeedView(Feed, false, null),
            (install, version) => SwitchPlans.For(install, version, HostOs.Linux, _ => "/usr/bin/npm"), T);
    }
}