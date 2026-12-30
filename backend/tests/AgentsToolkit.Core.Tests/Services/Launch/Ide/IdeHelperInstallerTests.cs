using System.IO.Compression;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Launch.Ide;

public class IdeHelperInstallerTests
{
    private static readonly LaunchApp WebStorm = new("webstorm", LaunchAppKind.JetBrains, "WebStorm 2026.3",
        @"C:\Programs\WebStorm\bin\webstorm64.exe", null, "2026.3", LaunchHelperState.Missing);

    private static readonly LaunchApp VsCode = new(LaunchAppIds.VsCode, LaunchAppKind.VsCode, "Visual Studio Code",
        @"C:\Programs\VS Code\Code.exe", null, "1.106.0", LaunchHelperState.Missing);

    [Fact]
    public void The_jetbrains_zip_replaces_an_older_plugin_and_the_restart_is_asked_for()
    {
        using var dir = new TempDir();
        var packages = dir.Combine("packages");
        WritePluginZip(Path.Combine(packages, IdeHelpers.JetBrainsPackage), IdeHelpers.Version);
        var plugins = dir.Combine("ide-plugins");
        WriteJar(Path.Combine(plugins, IdeHelpers.JetBrainsPluginName, "lib", "agents-toolkit-launcher-1.0.0.jar"), "1.0.0");

        var outcome = Installer(packages).Install(new FoundApp(WebStorm, plugins));

        Assert.Equal(new HelperInstallOutcome(LaunchHelperState.Installed, true, null), outcome);
        Assert.Equal([$"agents-toolkit-launcher-{IdeHelpers.Version}.jar"],
            Directory.GetFiles(Path.Combine(plugins, IdeHelpers.JetBrainsPluginName, "lib")).Select(Path.GetFileName));
        Assert.Equal([IdeHelpers.JetBrainsPluginName],
            Directory.GetDirectories(plugins).Select(Path.GetFileName)); // nothing staged is left behind
    }

    [Fact]
    public void A_zip_without_the_plugin_s_folder_fails_and_the_old_plugin_stays()
    {
        using var dir = new TempDir();
        var packages = dir.Combine("packages");
        Directory.CreateDirectory(packages);
        using (var archive = ZipFile.Open(Path.Combine(packages, IdeHelpers.JetBrainsPackage), ZipArchiveMode.Create))
            archive.CreateEntry("other/lib/x.jar");
        var plugins = dir.Combine("ide-plugins");
        WriteJar(Path.Combine(plugins, IdeHelpers.JetBrainsPluginName, "lib", "agents-toolkit-launcher-1.0.0.jar"), "1.0.0");

        var outcome = Installer(packages).Install(new FoundApp(WebStorm, plugins));

        Assert.Equal(LaunchHelperState.Missing, outcome.State);
        Assert.Contains($"no {IdeHelpers.JetBrainsPluginName}/ folder", outcome.Error);
        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.JetBrainsState(plugins));
        Assert.Equal([IdeHelpers.JetBrainsPluginName], Directory.GetDirectories(plugins).Select(Path.GetFileName));
    }

    [Fact]
    public void An_install_without_the_package_says_so()
    {
        using var dir = new TempDir();

        var outcome = Installer(dir.Combine("packages")).Install(new FoundApp(WebStorm, dir.Combine("ide-plugins")));

        Assert.False(outcome.RestartNeeded);
        Assert.Contains(IdeHelpers.JetBrainsPackage, outcome.Error);
    }

    [Fact]
    public void The_vsix_goes_in_through_the_vs_code_build_s_own_command_line()
    {
        using var dir = new TempDir();
        var packages = dir.Combine("packages");
        var vsix = dir.Write(Path.Combine("packages", IdeHelpers.VsCodePackage), "vsix");
        var extensions = dir.Combine("extensions");
        var runner = new InstallingRunner(() =>
            Directory.CreateDirectory(Path.Combine(extensions, $"{IdeHelpers.VsCodeExtensionId}-{IdeHelpers.Version}")));

        var outcome = Installer(packages, runner)
            .Install(new FoundApp(VsCode, extensions, @"C:\Programs\VS Code\resources\app\out\cli.js"));

        Assert.Equal(new HelperInstallOutcome(LaunchHelperState.Installed, false, null), outcome);
        var spec = Assert.Single(runner.Runs);
        Assert.Equal(VsCode.Path, spec.FileName);
        Assert.Equal([@"C:\Programs\VS Code\resources\app\out\cli.js", "--install-extension", vsix, "--force"],
            spec.Arguments);
    }

    [Fact]
    public void A_failed_vs_code_install_reports_what_the_command_said()
    {
        using var dir = new TempDir();
        var packages = dir.Combine("packages");
        dir.Write(Path.Combine("packages", IdeHelpers.VsCodePackage), "vsix");
        var runner = new InstallingRunner(() => { }, new CommandResult(1, "", "Failed Installing Extensions"));

        var outcome = Installer(packages, runner)
            .Install(new FoundApp(VsCode, dir.Combine("extensions"), @"C:\cli.js"));

        Assert.Equal(new HelperInstallOutcome(LaunchHelperState.Missing, false, "Failed Installing Extensions"), outcome);
    }

    [Fact]
    public void The_neovim_plugin_s_folder_replaces_an_older_one_and_the_restart_is_asked_for()
    {
        using var dir = new TempDir();
        var packages = dir.Combine("packages");
        dir.Write(Path.Combine("packages", IdeHelpers.NeovimPackage, IdeHelpers.NeovimVersionFile), IdeHelpers.Version);
        dir.Write(Path.Combine("packages", IdeHelpers.NeovimPackage, "lua", "agents_toolkit", "init.lua"), "return {}");
        dir.Write(Path.Combine("packages", IdeHelpers.NeovimPackage, IdeHelpers.NeovimLoaderFolder,
            IdeHelpers.NeovimLoaderFile), "-- loader");
        dir.Write(Path.Combine("nvim-data", "site", "plugin", IdeHelpers.NeovimLoaderFile), "-- old loader");
        var target = dir.Combine("nvim-data", "site", "pack", "agents-toolkit", "start", IdeHelpers.NeovimPluginName);
        dir.Write(Path.Combine("nvim-data", "site", "pack", "agents-toolkit", "start", IdeHelpers.NeovimPluginName,
            "old.lua"), "");
        var neovim = new LaunchApp(LaunchAppIds.Neovim, LaunchAppKind.Neovim, "Neovim", @"C:\Tools\nvim.exe");

        var outcome = Installer(packages).Install(new FoundApp(neovim, target));

        Assert.Equal(new HelperInstallOutcome(LaunchHelperState.Installed, true, null), outcome);
        Assert.True(File.Exists(Path.Combine(target, "lua", "agents_toolkit", "init.lua")));
        Assert.False(File.Exists(Path.Combine(target, "old.lua")));
        Assert.Equal("-- loader", File.ReadAllText(dir.Combine("nvim-data", "site", "plugin", IdeHelpers.NeovimLoaderFile)));
        Assert.Equal([IdeHelpers.NeovimLoaderFile],
            Directory.GetFiles(dir.Combine("nvim-data", "site", "plugin")).Select(Path.GetFileName));
        Assert.Equal([IdeHelpers.NeovimPluginName], Directory.GetDirectories(Path.GetDirectoryName(target)!)
            .Select(Path.GetFileName));
    }

    private static IdeHelperInstaller Installer(string packages, ICommandRunner? runner = null)
    {
        return new IdeHelperInstaller(HostOs.Windows, runner ?? new InstallingRunner(() => { }), packages,
            NullLogger<IdeHelperInstaller>.Instance);
    }

    /// <summary>The plugin's ZIP as plugins/jetbrains builds it: agents-toolkit-launcher/lib/agents-toolkit-launcher-&lt;version&gt;.jar.</summary>
    private static void WritePluginZip(string path, string version)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stage = new TempDir();
        WriteJar(stage.Combine(IdeHelpers.JetBrainsPluginName, "lib", $"agents-toolkit-launcher-{version}.jar"), version);
        ZipFile.CreateFromDirectory(stage.Path, path);
    }

    internal static void WriteJar(string path, string version)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.Delete(path);
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using var writer = new StreamWriter(archive.CreateEntry("META-INF/plugin.xml").Open());
        writer.Write($"<idea-plugin><id>{IdeHelpers.JetBrainsPluginId}</id><version>{version}</version></idea-plugin>");
    }

    /// <summary>Records the commands; "running" one does what the real install would (or nothing) and answers <paramref name="result" />.</summary>
    private sealed class InstallingRunner(Action effect, CommandResult? result = null) : ICommandRunner
    {
        public List<ProcessStartSpec> Runs { get; } = [];

        public CommandResult Run(ProcessStartSpec spec, string? input = null)
        {
            Runs.Add(spec);
            effect();
            return result ?? new CommandResult(0, "Extension was successfully installed.", "");
        }
    }
}
