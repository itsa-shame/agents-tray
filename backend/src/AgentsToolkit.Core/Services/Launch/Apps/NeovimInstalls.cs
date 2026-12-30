using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Services.Launch.Apps;

/// <summary>
///     LazyVim, the Neovim setup the tray's plugin is made for: Neovim's program (on PATH, else where its installers put
///     it) with a LazyVim config, and the folder the plugin goes into (a start package in Neovim's data folder, which the
///     plugin's loader brings in at Neovim's next start). A Neovim without LazyVim is not offered.
/// </summary>
public static class NeovimInstalls
{
    /// <summary>The name the method goes by: the plugin works in LazyVim only.</summary>
    public const string Name = "LazyVim";

    /// <summary>LazyVim, when this machine has Neovim and a LazyVim config: its program, the plugin's folder.</summary>
    /// <param name="variables">
    ///     The environment's variables (<c>XDG_CONFIG_HOME</c>, <c>XDG_DATA_HOME</c>); null = this process's.
    /// </param>
    public static FoundApp? Find(HostOs os, Machine machine, Func<string, string?> onPath,
        IReadOnlyDictionary<string, string> icons, Func<string, string?>? variables = null)
    {
        variables ??= Environment.GetEnvironmentVariable;
        if (Program(os, machine, onPath) is not { } program || !HasLazyVim(os, machine, variables)) return null;

        var plugin = PluginFolder(os, machine, variables);
        return new FoundApp(new LaunchApp(LaunchAppIds.Neovim, LaunchAppKind.Neovim, Name, program,
            icons.GetValueOrDefault("nvim"), null, IdeHelpers.NeovimState(plugin)), plugin);
    }

    /// <summary>
    ///     Whether Neovim is set up with LazyVim: the <c>lazyvim.json</c> LazyVim keeps in Neovim's config folder, or
    ///     LazyVim itself in lazy.nvim's plugin folder (<c>&lt;data&gt;/lazy/LazyVim</c>).
    /// </summary>
    private static bool HasLazyVim(HostOs os, Machine machine, Func<string, string?> variables)
    {
        return File.Exists(Path.Combine(ConfigFolder(os, machine, variables), "lazyvim.json")) ||
               Directory.Exists(Path.Combine(DataFolder(os, machine, variables), "lazy", "LazyVim"));
    }

    /// <summary>
    ///     Where the plugin goes: <c>&lt;data&gt;/site/pack/agents-toolkit/start/agents-toolkit-launcher</c>, where
    ///     <c>&lt;data&gt;</c> is Neovim's <c>stdpath("data")</c> (<c>%LOCALAPPDATA%\nvim-data</c>, else
    ///     <c>$XDG_DATA_HOME/nvim</c> or <c>~/.local/share/nvim</c>, macOS too; an <c>NVIM_APPNAME</c> is not read).
    /// </summary>
    private static string PluginFolder(HostOs os, Machine machine, Func<string, string?> variables)
    {
        return Path.Combine(DataFolder(os, machine, variables), "site", "pack", "agents-toolkit", "start",
            IdeHelpers.NeovimPluginName);
    }

    /// <summary>Neovim's <c>stdpath("data")</c>.</summary>
    private static string DataFolder(HostOs os, Machine machine, Func<string, string?> variables)
    {
        return os == HostOs.Windows
            ? Path.Combine(machine.LocalAppData, "nvim-data")
            : Path.Combine(XdgFolder(variables, "XDG_DATA_HOME", Path.Combine(machine.Home, ".local", "share")),
                "nvim");
    }

    /// <summary>
    ///     Neovim's <c>stdpath("config")</c>: <c>%LOCALAPPDATA%\nvim</c>, else <c>$XDG_CONFIG_HOME/nvim</c> or
    ///     <c>~/.config/nvim</c>.
    /// </summary>
    private static string ConfigFolder(HostOs os, Machine machine, Func<string, string?> variables)
    {
        return os == HostOs.Windows
            ? Path.Combine(machine.LocalAppData, "nvim")
            : Path.Combine(XdgFolder(variables, "XDG_CONFIG_HOME", Path.Combine(machine.Home, ".config")), "nvim");
    }

    private static string XdgFolder(Func<string, string?> variables, string variable, string fallback)
    {
        return variables(variable) is { Length: > 0 } folder ? folder : fallback;
    }

    /// <summary>The <c>nvim</c> program: on PATH, else its installers' places (a macOS app's PATH is short).</summary>
    private static string? Program(HostOs os, Machine machine, Func<string, string?> onPath)
    {
        var name = os == HostOs.Windows ? "nvim.exe" : "nvim";
        if (onPath(name) is { } found) return found;

        string[] places = os switch
        {
            HostOs.Windows =>
            [
                Path.Combine(machine.ProgramFiles, "Neovim", "bin", name),
                Path.Combine(machine.LocalAppData, "Programs", "Neovim", "bin", name),
                Path.Combine(machine.Home, "scoop", "shims", name)
            ],
            HostOs.MacOS =>
            [
                Path.Combine(machine.SystemRoot, "opt", "homebrew", "bin", name),
                Path.Combine(machine.SystemRoot, "usr", "local", "bin", name),
                Path.Combine(machine.Home, ".local", "bin", name) // the official release unpacked for one user
            ],
            _ =>
            [
                Path.Combine(machine.SystemRoot, "usr", "bin", name),
                Path.Combine(machine.Home, ".local", "bin", name),
                Path.Combine(machine.SystemRoot, "snap", "bin", name)
            ]
        };
        return places.FirstOrDefault(File.Exists);
    }
}
