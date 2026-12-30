using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class ClaudeInstallScanTests
{
    [Fact]
    public void Native_on_windows_reads_the_version_the_launcher_copies_and_lists_the_kept_ones()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        var launcher = machine.File("AAAA", "home", ".local", "bin", "claude.exe");
        machine.File("AAA", "home", ".local", "share", "claude", "versions", "2.1.330");
        machine.File("AAAA", "home", ".local", "share", "claude", "versions", "2.1.332");
        machine.File("x", "home", ".local", "share", "claude", "versions", "claude.exe.old.1764000000");

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal(InstallMethod.Native, install.Method);
        Assert.Equal(launcher, install.Executable);
        Assert.Equal("2.1.332", install.Version);
        Assert.Equal(["2.1.332", "2.1.330"], install.KeptVersions);
    }

    [Fact]
    public void Native_versions_follow_xdg_data_home()
    {
        using var machine = new ScannerFixture(HostOs.Linux);
        machine.XdgDataHome = machine.Combine("xdg");
        machine.File("AAAAA", "home", ".local", "bin", "claude");
        machine.File("AAAAA", "xdg", "claude", "versions", "2.1.331");

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal(("2.1.331", InstallMethod.Native), (install.Version, install.Method));
    }

    [Fact]
    public void Npm_on_windows_is_found_in_the_default_prefix_and_in_prefixes_on_path()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        var shim = machine.File("", "roaming", "npm", "claude.cmd");
        machine.File("""{"version":"2.1.300"}""", "roaming", "npm", "node_modules", "@anthropic-ai", "claude-code",
            "package.json");
        var customShim = machine.File("", "nvm", "claude.cmd");
        machine.File("""{"version":"2.1.250"}""", "nvm", "node_modules", "@anthropic-ai", "claude-code",
            "package.json");
        machine.PathEntries.Add(machine.Combine("nvm"));

        var installs = machine.Scan(AgentKind.Claude).Installs;

        Assert.Equal(
            [(InstallMethod.Npm, shim, "2.1.300"), (InstallMethod.Npm, customShim, "2.1.250")],
            installs.Select(i => (i.Method, i.Executable, i.Version)));
        Assert.All(installs, install => Assert.Equal("@anthropic-ai/claude-code", install.PackageId));
    }

    [Fact]
    public void Npm_on_unix_reads_the_package_next_to_the_prefix_bin()
    {
        using var machine = new ScannerFixture(HostOs.Linux);
        var bin = machine.File("", "prefix", "bin", "claude");
        machine.File("""{"version":"2.1.320"}""", "prefix", "lib", "node_modules", "@anthropic-ai", "claude-code",
            "package.json");
        machine.PathEntries.Add(machine.Combine("prefix", "bin"));

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal((InstallMethod.Npm, bin, "2.1.320"), (install.Method, install.Executable, install.Version));
    }

    [Fact]
    public void Homebrew_cask_version_is_its_caskroom_folder()
    {
        using var machine = new ScannerFixture(HostOs.MacOS);
        machine.File("", "brew", "Caskroom", "claude-code", "2.1.326", "claude");
        var bin = machine.File("", "brew", "bin", "claude");
        machine.PathEntries.Add(machine.Combine("brew", "bin"));

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal((InstallMethod.Homebrew, bin, "2.1.326", "claude-code"),
            (install.Method, install.Executable, install.Version, install.PackageId));
    }

    [Fact]
    public void Homebrew_latest_channel_cask_counts_too()
    {
        using var machine = new ScannerFixture(HostOs.MacOS);
        machine.File("", "brew", "Caskroom", "claude-code@latest", "2.1.332", "claude");

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal(("claude-code@latest", "2.1.332"), (install.PackageId, install.Version));
    }

    [Fact]
    public void Winget_takes_the_link_on_path_and_the_version_winget_recorded()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        machine.File("", "local", "Microsoft", "WinGet", "Packages",
            "Anthropic.ClaudeCode_Microsoft.Winget.Source_8wekyb3d8bbwe", "claude.exe");
        var link = machine.File("", "local", "Microsoft", "WinGet", "Links", "claude.exe");
        machine.UninstallVersions["Anthropic.ClaudeCode_Microsoft.Winget.Source_8wekyb3d8bbwe"] = "2.1.331";

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal((InstallMethod.WinGet, link, "2.1.331", "Anthropic.ClaudeCode"),
            (install.Method, install.Executable, install.Version, install.PackageId));
    }

    [Fact]
    public void A_linux_package_is_read_from_the_dpkg_database()
    {
        using var machine = new ScannerFixture(HostOs.Linux);
        var bin = machine.File("", "root", "usr", "bin", "claude");
        machine.File("Package: claude-code\nStatus: install ok installed\nVersion: 2.1.330-1\n", "root", "var", "lib",
            "dpkg", "status");

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal((InstallMethod.SystemPackage, bin, "2.1.330"),
            (install.Method, install.Executable, install.Version));
    }

    [Fact]
    public void The_old_local_install_is_listed_with_its_package_version()
    {
        using var machine = new ScannerFixture(HostOs.MacOS);
        var local = machine.File("", "home", ".claude", "local", "claude");
        machine.File("""{"version":"1.0.90"}""", "home", ".claude", "local", "node_modules", "@anthropic-ai",
            "claude-code", "package.json");

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal((InstallMethod.LegacyLocal, local, "1.0.90"),
            (install.Method, install.Executable, install.Version));
    }

    [Fact]
    public void Anything_else_on_path_is_other_and_asked_for_its_version()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        var exe = machine.File("", "tools", "claude.exe");
        machine.PathEntries.Add(machine.Combine("tools"));
        machine.ProbedVersions[exe] = "2.1.200";

        var install = Assert.Single(machine.Scan(AgentKind.Claude).Installs);

        Assert.Equal((InstallMethod.Other, exe, "2.1.200"), (install.Method, install.Executable, install.Version));
    }

    [Fact]
    public void Known_installs_are_not_asked_and_a_path_entry_of_one_is_not_listed_twice()
    {
        using var machine = new ScannerFixture(HostOs.MacOS);
        machine.File("", "brew", "Caskroom", "claude-code", "2.1.326", "claude");
        machine.File("", "brew", "bin", "claude");
        machine.PathEntries.Add(machine.Combine("brew", "bin"));
        machine.PathEntries.Add(machine.Combine("brew", "bin") + Path.DirectorySeparatorChar);

        var installs = machine.Scan(AgentKind.Claude).Installs;

        Assert.Single(installs);
        Assert.Empty(machine.Probed);
    }

    [Fact]
    public void The_path_winner_is_the_first_entry_and_on_windows_an_exe_before_a_cmd()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        machine.File("", "a", "claude.cmd");
        var exe = machine.File("", "a", "claude.exe");
        machine.File("", "b", "claude.exe");
        machine.PathEntries.AddRange([machine.Combine("a"), machine.Combine("b")]);

        Assert.Equal(exe, machine.Scan(AgentKind.Claude).OnPath);
    }

    [Fact]
    public void The_default_is_the_native_install_like_the_launcher_picks_it_then_the_path_winner()
    {
        using var machine = new ScannerFixture(HostOs.Windows);
        var native = machine.File("A", "home", ".local", "bin", "claude.exe");
        var shim = machine.File("", "roaming", "npm", "claude.cmd");
        machine.File("""{"version":"2.1.300"}""", "roaming", "npm", "node_modules", "@anthropic-ai", "claude-code",
            "package.json");
        machine.PathEntries.Add(machine.Combine("roaming", "npm"));

        var installs = machine.Scan(AgentKind.Claude);

        Assert.Equal(shim, installs.OnPath);
        Assert.Equal(native, installs.Default?.Executable);
    }

    [Fact]
    public void Nothing_installed_is_an_empty_list()
    {
        using var machine = new ScannerFixture(HostOs.Linux);

        var installs = machine.Scan(AgentKind.Claude);

        Assert.Empty(installs.Installs);
        Assert.Null(installs.Default);
        Assert.Null(installs.OnPath);
    }
}