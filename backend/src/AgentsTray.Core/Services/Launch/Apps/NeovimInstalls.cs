using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Apps.Models;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Domain.Launch.Methods;

namespace AgentsTray.Core.Services.Launch.Apps;

/// <summary>
///     Neovim: its program (on PATH, else where its installers put it) and the folder the tray's plugin goes into (a start
///     package in Neovim's data folder, loaded at Neovim's next start).
/// </summary>
public static class NeovimInstalls
{
    /// <summary>Neovim, when this machine has it: its program, the plugin's folder as the helper folder.</summary>
    public static FoundApp? Find(HostOs os, Machine machine, Func<string, string?> onPath,
        IReadOnlyDictionary<string, string> icons)
    {
        if (Program(os, machine, onPath) is not { } program) return null;

        var plugin = PluginFolder(os, machine);
        return new FoundApp(new LaunchApp(LaunchAppIds.Neovim, LaunchAppKind.Neovim, "Neovim", program,
            icons.GetValueOrDefault("nvim"), null, IdeHelpers.NeovimState(plugin)), plugin);
    }

    /// <summary>
    ///     Where the plugin goes: <c>&lt;data&gt;/site/pack/agents-tray/start/agents-tray-launcher</c>, where
    ///     <c>&lt;data&gt;</c> is Neovim's <c>stdpath("data")</c> (<c>%LOCALAPPDATA%\nvim-data</c>, else
    ///     <c>$XDG_DATA_HOME/nvim</c> or <c>~/.local/share/nvim</c>, macOS too; an <c>NVIM_APPNAME</c> is not read).
    /// </summary>
    public static string PluginFolder(HostOs os, Machine machine)
    {
        var data = os == HostOs.Windows
            ? Path.Combine(machine.LocalAppData, "nvim-data")
            : Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } xdg
                ? xdg
                : Path.Combine(machine.Home, ".local", "share"), "nvim");
        return Path.Combine(data, "site", "pack", "agents-tray", "start", IdeHelpers.NeovimPluginName);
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
