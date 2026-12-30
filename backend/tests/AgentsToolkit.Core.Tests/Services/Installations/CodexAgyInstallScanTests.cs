using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class CodexAgyInstallScanTests
{
    private const string CodexPackage =
        """{"layoutVersion":1,"version":"0.172.0","target":"x86_64-pc-windows-msvc","entrypoint":"bin/codex.exe"}""";

    [Fact]
    public void Codex_standalone_on_windows_runs_through_its_bin_folder_and_lists_the_releases_on_disk()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        machine.File(CodexPackage, "home", ".codex", "packages", "standalone", "current", "codex-package.json");
        machine.File("", "home", ".codex", "packages", "standalone", "current", "bin", "codex.exe");
        machine.File("", "home", ".codex", "packages", "standalone", "releases", "0.171.0-x86_64-pc-windows-msvc",
            "bin", "codex.exe");
        machine.File("", "home", ".codex", "packages", "standalone", "releases", "0.172.0-x86_64-pc-windows-msvc",
            "bin", "codex.exe");
        var bin = machine.File("", "local", "Programs", "OpenAI", "Codex", "bin", "codex.exe");

        var install = Assert.Single(machine.Scan(AgentKind.Codex).Installs);

        Assert.Equal((InstallMethod.Standalone, bin, "0.172.0"), (install.Method, install.Executable, install.Version));
        Assert.Equal(["0.172.0", "0.171.0"], install.KeptVersions);
    }

    [Fact]
    public void Codex_standalone_on_unix_uses_codex_home_and_the_local_bin_link()
    {
        using var machine = new ScannerFixture(HostOs.Linux);
        machine.CodexHome = machine.Combine("codex-home");
        machine.File(CodexPackage, "codex-home", "packages", "standalone", "current", "codex-package.json");
        machine.File("", "codex-home", "packages", "standalone", "current", "bin", "codex");
        var link = machine.File("", "home", ".local", "bin", "codex");

        var install = Assert.Single(machine.Scan(AgentKind.Codex).Installs);

        Assert.Equal((InstallMethod.Standalone, link), (install.Method, install.Executable));
    }

    [Fact]
    public void Codex_daemon_package_is_not_an_install_but_its_version_is_kept()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        machine.File(CodexPackage, "home", ".codex", "packages", "app-server-daemon", "current", "codex-package.json");
        machine.File("", "home", ".codex", "packages", "app-server-daemon", "current", "bin", "codex.exe");

        var installs = machine.Scan(AgentKind.Codex);

        Assert.Empty(installs.Installs);
        Assert.Equal("0.172.0", installs.DaemonVersion);
    }

    [Fact]
    public void Codex_npm_and_homebrew()
    {
        using var windows = new ScannerFixture(HostOs.Windows);
        var shim = windows.File("", "roaming", "npm", "codex.cmd");
        windows.File("""{"version":"0.171.0"}""", "roaming", "npm", "node_modules", "@openai", "codex", "package.json");
        using var mac = new ScannerFixture(HostOs.MacOS);
        mac.File("", "brew", "Caskroom", "codex", "0.170.0", "codex");
        var bin = mac.File("", "brew", "bin", "codex");

        var npm = Assert.Single(windows.Scan(AgentKind.Codex).Installs);
        var brew = Assert.Single(mac.Scan(AgentKind.Codex).Installs);

        Assert.Equal((InstallMethod.Npm, shim, "0.171.0", "@openai/codex"),
            (npm.Method, npm.Executable, npm.Version, npm.PackageId));
        Assert.Equal((InstallMethod.Homebrew, bin, "0.170.0", "codex"),
            (brew.Method, brew.Executable, brew.Version, brew.PackageId));
    }

    [Fact]
    public void Codex_winget_package_exe_is_used_when_there_is_no_link()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        var exe = machine.File("", "local", "Microsoft", "WinGet", "Packages",
            "OpenAI.Codex_Microsoft.Winget.Source_8wekyb3d8bbwe",
            "codex-x86_64-pc-windows-msvc.exe");
        machine.UninstallVersions["OpenAI.Codex_Microsoft.Winget.Source_8wekyb3d8bbwe"] = "0.169.0";

        var install = Assert.Single(machine.Scan(AgentKind.Codex).Installs);

        Assert.Equal((InstallMethod.WinGet, exe, "0.169.0"), (install.Method, install.Executable, install.Version));
    }

    [Fact]
    public void Codex_bun_global()
    {
        using var machine = new ScannerFixture(HostOs.Linux);
        var bin = machine.File("", "home", ".bun", "bin", "codex");
        machine.File("""{"version":"0.168.0"}""", "home", ".bun", "install", "global", "node_modules", "@openai",
            "codex", "package.json");

        var install = Assert.Single(machine.Scan(AgentKind.Codex).Installs);

        Assert.Equal((InstallMethod.Bun, bin, "0.168.0"), (install.Method, install.Executable, install.Version));
    }

    [Fact]
    public void Agy_script_install_is_asked_for_its_version_and_lists_the_app_s_backups()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        var exe = machine.File("", "local", "agy", "bin", "agy.exe");
        machine.ProbedVersions[exe] = "1.5.18";
        machine.File("", "backups", "1.5.17", "agy.exe");
        machine.File("", "backups", "1.5.16", "agy.exe");
        machine.File("", "backups", "junk", "agy.exe");

        var install = Assert.Single(machine.Scan(AgentKind.Antigravity).Installs);

        Assert.Equal((InstallMethod.Script, exe, "1.5.18"), (install.Method, install.Executable, install.Version));
        Assert.Equal(["1.5.17", "1.5.16"], install.KeptVersions);
    }

    [Fact]
    public void Agy_script_install_on_unix_is_in_local_bin()
    {
        using var machine = new ScannerFixture(HostOs.MacOS);
        var exe = machine.File("", "home", ".local", "bin", "agy");

        Assert.Equal(exe, Assert.Single(machine.Scan(AgentKind.Antigravity).Installs).Executable);
    }

    [Fact]
    public void Agy_homebrew_cask_reads_the_version_before_the_build()
    {
        using var machine = new ScannerFixture(HostOs.MacOS);
        machine.File("", "brew", "Caskroom", "antigravity-cli", "1.5.18,6386224290725888", "antigravity");
        var wrapper = machine.File("", "brew", "bin", "agy");

        var install = Assert.Single(machine.Scan(AgentKind.Antigravity).Installs);

        Assert.Equal((InstallMethod.Homebrew, wrapper, "1.5.18", "antigravity-cli"),
            (install.Method, install.Executable, install.Version, install.PackageId));
        Assert.Empty(machine.Probed);
    }

    [Fact]
    public void Agy_winget_asks_the_binary_because_its_updater_moves_on_without_winget()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        machine.File("", "local", "Microsoft", "WinGet", "Packages",
            "Google.AntigravityCLI_Microsoft.Winget.Source_8wekyb3d8bbwe", "agy.exe");
        var link = machine.File("", "local", "Microsoft", "WinGet", "Links", "agy.exe");
        machine.UninstallVersions["Google.AntigravityCLI_Microsoft.Winget.Source_8wekyb3d8bbwe"] = "1.5.17";
        machine.ProbedVersions[link] = "1.5.19";

        var install = Assert.Single(machine.Scan(AgentKind.Antigravity).Installs);

        Assert.Equal((InstallMethod.WinGet, link, "1.5.19"), (install.Method, install.Executable, install.Version));
    }

    [Fact]
    public void Scanning_every_agent_returns_one_result_each()
    {
        using var machine = new ScannerFixture(HostOs.Windows);

        var all = TestAgents.Service.All.Select(machine.Scanner().Scan).ToList();

        Assert.Equal(AgentKinds.All, all.Select(result => result.Agent));
    }
}