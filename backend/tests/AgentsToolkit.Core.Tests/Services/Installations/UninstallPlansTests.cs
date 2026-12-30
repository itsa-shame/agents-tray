using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Tests.Services.Installations;

/// <summary>Paths are built for the machine the tests run on, so they read as real ones there.</summary>
public class UninstallPlansTests
{
    private static readonly string Home = Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "Users", "user");
    private static readonly string LocalAppData = Path.Combine(Home, "AppData", "Local");
    private static readonly InstallEnvironment Unix = new(HostOs.MacOS, Home, null, null, null, []);
    private static readonly InstallEnvironment Windows = new(HostOs.Windows, Home, LocalAppData, null, null, []);

    private static readonly Func<string, string?> Tools = tool => Path.Combine(Home, "tools", tool);

    private static string Under(params string[] parts)
    {
        return Path.Combine([Home, .. parts]);
    }

    [Fact]
    public void Claude_s_native_install_goes_with_its_versions_folder()
    {
        var install = new AgentInstall(AgentKind.Claude, InstallMethod.Native, Under(".local", "bin", "claude"),
            "2.1.332");

        var plan = Assert.IsType<SwitchPlan.RemoveFiles>(UninstallPlans.For(install, Unix, Tools));

        Assert.Equal([Under(".local", "bin", "claude"), Under(".local", "share", "claude")], plan.Paths);
    }

    [Fact]
    public void Codex_s_standalone_install_goes_with_its_link()
    {
        var install = new AgentInstall(AgentKind.Codex, InstallMethod.Standalone, Under(".local", "bin", "codex"),
            "0.172.0");

        var plan = Assert.IsType<SwitchPlan.RemoveFiles>(UninstallPlans.For(install, Unix, Tools));

        Assert.Equal([Under(".codex", "packages", "standalone"), Under(".local", "bin", "codex")], plan.Paths);
    }

    [Fact]
    public void On_windows_the_installers_folders_go_whole()
    {
        var codex = new AgentInstall(AgentKind.Codex, InstallMethod.Standalone,
            Path.Combine(LocalAppData, "Programs", "OpenAI", "Codex", "bin", "codex.exe"), "0.172.0");
        var agy = new AgentInstall(AgentKind.Antigravity, InstallMethod.Script,
            Path.Combine(LocalAppData, "agy", "bin", "agy.exe"), "1.5.19");

        var codexPlan = Assert.IsType<SwitchPlan.RemoveFiles>(UninstallPlans.For(codex, Windows, Tools));
        var agyPlan = Assert.IsType<SwitchPlan.RemoveFiles>(UninstallPlans.For(agy, Windows, Tools));

        Assert.Equal(
            [Under(".codex", "packages", "standalone"), Path.Combine(LocalAppData, "Programs", "OpenAI", "Codex")],
            codexPlan.Paths);
        Assert.Equal([Path.Combine(LocalAppData, "agy")], agyPlan.Paths);
    }

    [Fact]
    public void Package_managers_remove_their_own_package()
    {
        var npm = new AgentInstall(AgentKind.Codex, InstallMethod.Npm, Under(".npm-global", "bin", "codex"), "0.172.0")
            { PackageId = "@openai/codex" };
        var brew = new AgentInstall(AgentKind.Claude, InstallMethod.Homebrew, "/opt/homebrew/bin/claude", "2.1.326")
            { PackageId = "claude-code" };
        var winget = new AgentInstall(AgentKind.Antigravity, InstallMethod.WinGet,
            Path.Combine(LocalAppData, "agy.exe"), "1.5.19")
        {
            PackageId = "Google.AntigravityCLI"
        };

        var npmPlan = Assert.IsType<SwitchPlan.Run>(UninstallPlans.For(npm, Unix, Tools));
        var brewPlan = Assert.IsType<SwitchPlan.Run>(UninstallPlans.For(brew, Unix, Tools));
        var wingetPlan = Assert.IsType<SwitchPlan.Run>(UninstallPlans.For(winget, Windows, Tools));

        Assert.Equal(
            ["uninstall", "--global", "--prefix", SwitchPlans.NpmPrefix(npm.Executable, HostOs.MacOS), "@openai/codex"],
            npmPlan.Spec.Arguments);
        Assert.Equal(["uninstall", "--cask", "claude-code"], brewPlan.Spec.Arguments);
        Assert.Equal(["uninstall", "--id", "Google.AntigravityCLI", "--exact"], wingetPlan.Spec.Arguments);
    }

    [Fact]
    public void A_missing_package_manager_says_which()
    {
        var brew = new AgentInstall(AgentKind.Claude, InstallMethod.Homebrew, "/opt/homebrew/bin/claude", "2.1.326")
            { PackageId = "claude-code" };

        var plan = Assert.IsType<SwitchPlan.Unsupported>(UninstallPlans.For(brew, Unix, _ => null));

        Assert.Equal(SwitchBlock.ToolMissing, plan.Reason);
        Assert.Equal("brew", plan.Tool);
    }

    [Theory]
    [InlineData(InstallMethod.SystemPackage, SwitchBlock.SystemPackage)]
    [InlineData(InstallMethod.Other, SwitchBlock.UnknownInstall)]
    public void Distribution_packages_and_unknown_installs_are_left_to_the_user(InstallMethod method,
        SwitchBlock reason)
    {
        var install = new AgentInstall(AgentKind.Claude, method, "/usr/bin/claude", "2.1.300");

        Assert.Equal(reason, Assert.IsType<SwitchPlan.Unsupported>(UninstallPlans.For(install, Unix, Tools)).Reason);
    }

    [Fact]
    public void Only_paths_inside_home_or_local_app_data_may_be_removed()
    {
        Assert.True(UninstallPlans.IsRemovable(Under(".local", "share", "claude"), Windows));
        Assert.True(UninstallPlans.IsRemovable(Path.Combine(LocalAppData, "agy"), Windows));
        Assert.False(UninstallPlans.IsRemovable(Home, Windows));
        Assert.False(UninstallPlans.IsRemovable(LocalAppData, Windows));
        Assert.False(UninstallPlans.IsRemovable(Under("AppData"), Windows)); // holds %LOCALAPPDATA%
        Assert.False(UninstallPlans.IsRemovable(Home + "2", Windows));
        Assert.False(UninstallPlans.IsRemovable(Path.Combine(Path.GetPathRoot(Home)!, "opt", "homebrew"), Windows));
        Assert.False(UninstallPlans.IsRemovable(Under("..", "other"), Windows));
    }
}