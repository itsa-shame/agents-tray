using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Tests.Services.Launch.Apps;

public class NeovimInstallsTests
{
    private static readonly IReadOnlyDictionary<string, string> NoIcons = new Dictionary<string, string>();

    /// <summary>No XDG variables: a runner's own (GitHub's sets XDG_CONFIG_HOME) stays out of the tests.</summary>
    private static readonly Func<string, string?> NoVariables = _ => null;

    [Fact]
    public void Neovim_on_path_with_lazyvim_is_an_ide_whose_plugin_goes_into_its_start_packages()
    {
        using var dir = new TempDir();
        var machine = new Machine(dir.Combine("home"), dir.Combine("local"), dir.Combine("roaming"), dir.Combine("pf"));
        dir.Write(Path.Combine("local", "nvim", "lazyvim.json"), "{}");

        var found = NeovimInstalls.Find(HostOs.Windows, machine, name => name == "nvim.exe" ? @"C:\Tools\nvim.exe" : null,
            NoIcons);

        Assert.NotNull(found);
        Assert.Equal((LaunchAppIds.Neovim, LaunchAppKind.Neovim, "LazyVim", @"C:\Tools\nvim.exe"),
            (found.App.Id, found.App.Kind, found.App.Name, found.App.Path));
        Assert.True(found.App.IsIde);
        Assert.Equal(LaunchHelperState.Missing, found.App.Helper);
        Assert.Equal(Path.Combine(machine.LocalAppData, "nvim-data", "site", "pack", "agents-toolkit", "start",
            IdeHelpers.NeovimPluginName), found.HelperFolder);
    }

    [Fact]
    public void Windows_finds_neovim_where_its_installer_puts_it_and_linux_from_its_package()
    {
        using var dir = new TempDir();
        var machine = new Machine(dir.Combine("home"), dir.Combine("local"), dir.Combine("roaming"), dir.Combine("pf"))
            { SystemRoot = dir.Combine("root") };
        var windows = dir.Write(Path.Combine("pf", "Neovim", "bin", "nvim.exe"), "");
        var linux = dir.Write(Path.Combine("root", "usr", "bin", "nvim"), "");
        dir.Write(Path.Combine("local", "nvim", "lazyvim.json"), "{}");
        dir.Write(Path.Combine("home", ".config", "nvim", "lazyvim.json"), "{}");

        Assert.Equal(windows, NeovimInstalls.Find(HostOs.Windows, machine, _ => null, NoIcons)?.App.Path);
        var onLinux = NeovimInstalls.Find(HostOs.Linux, machine, _ => null,
            new Dictionary<string, string> { ["nvim"] = "nvim" }, NoVariables);
        Assert.Equal((linux, "nvim"), (onLinux?.App.Path, onLinux?.App.Icon));
        Assert.Null(NeovimInstalls.Find(HostOs.MacOS, machine, _ => null, NoIcons, NoVariables));

        var forOneUser = dir.Write(Path.Combine("home", ".local", "bin", "nvim"), "");
        Assert.Equal(forOneUser, NeovimInstalls.Find(HostOs.MacOS, machine, _ => null, NoIcons, NoVariables)?.App.Path);
    }

    [Fact]
    public void Linux_reads_neovim_s_folders_from_the_xdg_variables()
    {
        using var dir = new TempDir();
        var machine = new Machine(dir.Combine("home"), "", "", "") { SystemRoot = dir.Combine("root") };
        dir.Write(Path.Combine("root", "usr", "bin", "nvim"), "");
        dir.Write(Path.Combine("home", ".config", "nvim", "lazyvim.json"), "{}"); // not read: XDG_CONFIG_HOME is set
        Func<string, string?> xdg = name => name switch
        {
            "XDG_CONFIG_HOME" => dir.Combine("config"),
            "XDG_DATA_HOME" => dir.Combine("data"),
            _ => null
        };

        Assert.Null(NeovimInstalls.Find(HostOs.Linux, machine, _ => null, NoIcons, xdg));

        dir.Write(Path.Combine("config", "nvim", "lazyvim.json"), "{}");
        Assert.Equal(dir.Combine("data", "nvim", "site", "pack", "agents-toolkit", "start", IdeHelpers.NeovimPluginName),
            NeovimInstalls.Find(HostOs.Linux, machine, _ => null, NoIcons, xdg)?.HelperFolder);
    }

    [Fact]
    public void Neovim_without_lazyvim_is_not_offered_and_lazyvim_s_own_folder_counts_too()
    {
        using var dir = new TempDir();
        var machine = new Machine(dir.Combine("home"), dir.Combine("local"), dir.Combine("roaming"), dir.Combine("pf"));
        Func<string, string?> onPath = name => name == "nvim.exe" ? @"C:\Tools\nvim.exe" : null;

        Assert.Null(NeovimInstalls.Find(HostOs.Windows, machine, onPath, NoIcons));

        Directory.CreateDirectory(dir.Combine("local", "nvim-data", "lazy", "LazyVim"));
        Assert.Equal("LazyVim", NeovimInstalls.Find(HostOs.Windows, machine, onPath, NoIcons)?.App.Name);
    }

    [Fact]
    public void The_plugin_s_state_is_the_version_in_its_version_file_and_its_loader()
    {
        using var dir = new TempDir();
        var start = Path.Combine("nvim-data", "site", "pack", "agents-toolkit", "start", IdeHelpers.NeovimPluginName);
        var plugin = dir.Combine(start);
        var version = Path.Combine(start, IdeHelpers.NeovimVersionFile);

        Assert.Equal(LaunchHelperState.Missing, IdeHelpers.NeovimState(plugin));

        dir.Write(version, "1.0.0\n");
        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.NeovimState(plugin));

        dir.Write(version, IdeHelpers.Version + "\n");
        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.NeovimState(plugin)); // no loader: lazy.nvim skips it

        dir.Write(Path.Combine("nvim-data", "site", "plugin", IdeHelpers.NeovimLoaderFile), "");
        Assert.Equal(dir.Combine("nvim-data", "site", "plugin", IdeHelpers.NeovimLoaderFile),
            IdeHelpers.NeovimLoaderPath(plugin));
        Assert.Equal(LaunchHelperState.Installed, IdeHelpers.NeovimState(plugin));

        dir.Write(version, "not a version");
        Assert.Equal(LaunchHelperState.Outdated, IdeHelpers.NeovimState(plugin));
    }
}
