using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Services.Launch.Apps;

/// <summary>
///     The terminals agents can start in on each OS: the system's one first (listed even when its program is missing),
///     then the others found on this machine.
/// </summary>
public static class TerminalApps
{
    private static readonly (string Id, string Name, string Bundle)[] MacTerminals =
    [
        (LaunchAppIds.Iterm2, "iTerm2", "iTerm.app"),
        (LaunchAppIds.Ghostty, "Ghostty", "Ghostty.app"),
        (LaunchAppIds.WezTerm, "WezTerm", "WezTerm.app"),
        (LaunchAppIds.Kitty, "kitty", "kitty.app"),
        (LaunchAppIds.Alacritty, "Alacritty", "Alacritty.app")
    ];

    /// <summary>Linux: the icon theme's name of a terminal, for one whose desktop entry gives none (xdg-terminal-exec).</summary>
    private const string TerminalIcon = "utilities-terminal";

    private static readonly IReadOnlyDictionary<string, string> LinuxNames = new Dictionary<string, string>
    {
        ["xdg-terminal-exec"] = "xdg-terminal-exec",
        ["alacritty"] = "Alacritty",
        ["kitty"] = "kitty",
        ["ghostty"] = "Ghostty",
        ["foot"] = "foot",
        ["wezterm"] = "WezTerm",
        ["ptyxis"] = "Ptyxis",
        ["gnome-terminal"] = "GNOME Terminal",
        ["kgx"] = "Console",
        ["konsole"] = "Konsole",
        ["xfce4-terminal"] = "Xfce Terminal",
        ["tilix"] = "Tilix",
        ["xterm"] = "XTerm"
    };

    /// <summary>The system's terminal: the method of a launch while no default is chosen.</summary>
    public static string SystemId(HostOs os)
    {
        return os switch
        {
            HostOs.Windows => LaunchAppIds.WindowsTerminal,
            HostOs.MacOS => LaunchAppIds.MacTerminal,
            _ => LaunchAppIds.LinuxTerminal
        };
    }

    /// <param name="onPath">The full path of a program on PATH, or null.</param>
    /// <param name="linuxTerminal">Linux: the terminal Launch › Terminal resolves to (typed, else automatic).</param>
    /// <param name="linuxIcons">Linux: the programs' icons (<see cref="DesktopEntries.Icons" />).</param>
    public static IEnumerable<FoundApp> Find(HostOs os, Machine machine, Func<string, string?> onPath,
        string linuxTerminal, IReadOnlyDictionary<string, string> linuxIcons)
    {
        return os switch
        {
            HostOs.Windows => Windows(machine, onPath),
            HostOs.MacOS => Mac(machine),
            _ => Linux(onPath, linuxTerminal, linuxIcons)
        };
    }

    private static IEnumerable<FoundApp> Windows(Machine machine, Func<string, string?> onPath)
    {
        var wt = onPath(WindowsTerminalCommands.Terminal);
        yield return Terminal(LaunchAppIds.WindowsTerminal, "Windows Terminal", wt ?? WindowsTerminalCommands.Terminal,
            wt);

        var systemRoot = Environment.GetEnvironmentVariable("SystemRoot") is { Length: > 0 } root ? root : @"C:\Windows";
        var conhost = Path.Combine(systemRoot, "System32", "conhost.exe");
        if (File.Exists(conhost)) yield return Terminal(LaunchAppIds.Console, "Console", conhost, conhost);

        if (FirstFile(onPath("wezterm-gui.exe"), Path.Combine(machine.ProgramFiles, "WezTerm", "wezterm-gui.exe"))
            is { } wezterm)
            yield return Terminal(LaunchAppIds.WezTerm, "WezTerm", wezterm, wezterm);

        if (FirstFile(onPath("alacritty.exe"), Path.Combine(machine.ProgramFiles, "Alacritty", "alacritty.exe"))
            is { } alacritty)
            yield return Terminal(LaunchAppIds.Alacritty, "Alacritty", alacritty, alacritty);
    }

    private static IEnumerable<FoundApp> Mac(Machine machine)
    {
        var terminal = Path.Combine(machine.SystemRoot, "System", "Applications", "Utilities", "Terminal.app");
        yield return Terminal(LaunchAppIds.MacTerminal, "Terminal", terminal, terminal);

        foreach (var (id, name, bundle) in MacTerminals)
            if (MacBundle(machine, bundle) is { } path)
                yield return Terminal(id, name, path, path);
    }

    private static IEnumerable<FoundApp> Linux(Func<string, string?> onPath, string linuxTerminal,
        IReadOnlyDictionary<string, string> icons)
    {
        // The system's entry is the terminal Launch › Terminal resolves to, by its full path and its icon; that program's
        // own entry would only repeat it.
        var automatic = Path.GetFileName(linuxTerminal);
        yield return Terminal(LaunchAppIds.LinuxTerminal, NameOf(automatic), onPath(linuxTerminal) ?? linuxTerminal,
            icons.GetValueOrDefault(automatic) ?? TerminalIcon);

        foreach (var program in LinuxTerminals.Preferred)
            if (program != automatic && LaunchAppIds.IsId(program) && onPath(program) is { } path)
                yield return Terminal(program, NameOf(program), path, icons.GetValueOrDefault(program) ?? TerminalIcon);
    }

    /// <summary>The bundle in /Applications or ~/Applications; its executable is <see cref="MacExecutable" />.</summary>
    public static string? MacBundle(Machine machine, string bundle)
    {
        return new[]
            {
                Path.Combine(machine.SystemRoot, "Applications", bundle),
                Path.Combine(machine.Home, "Applications", bundle)
            }
            .FirstOrDefault(Directory.Exists);
    }

    /// <summary>A macOS terminal's program inside its bundle (kitty, wezterm, alacritty, ghostty).</summary>
    public static string MacExecutable(string bundle, string program)
    {
        return Path.Combine(bundle, "Contents", "MacOS", program);
    }

    private static string NameOf(string program)
    {
        return LinuxNames.GetValueOrDefault(program, program);
    }

    private static FoundApp Terminal(string id, string name, string path, string? icon)
    {
        return new FoundApp(new LaunchApp(id, LaunchAppKind.Terminal, name, path, icon));
    }

    private static string? FirstFile(params string?[] candidates)
    {
        return candidates.FirstOrDefault(candidate => candidate is not null && File.Exists(candidate));
    }
}
