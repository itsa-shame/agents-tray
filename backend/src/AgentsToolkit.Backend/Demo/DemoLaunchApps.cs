using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Backend.Demo;

/// <summary>
///     The launch methods of a screenshot run: a few terminals and IDEs of each system at made-up places (one IDE with the
///     plugin, one without), nothing read from the machine.
/// </summary>
public static class DemoLaunchApps
{
    public static IReadOnlyList<FoundApp> For(HostOs os, string home)
    {
        return os switch
        {
            HostOs.Windows =>
            [
                Terminal(LaunchAppIds.WindowsTerminal, "Windows Terminal",
                    $@"{home}\AppData\Local\Microsoft\WindowsApps\wt.exe"),
                Terminal(LaunchAppIds.Console, "Console", @"C:\Windows\System32\conhost.exe"),
                Terminal(LaunchAppIds.WezTerm, "WezTerm", @"C:\Program Files\WezTerm\wezterm-gui.exe"),
                Ide(LaunchAppIds.VsCode, LaunchAppKind.VsCode, "Visual Studio Code",
                    $@"{home}\AppData\Local\Programs\Microsoft VS Code\Code.exe", "1.106.2", LaunchHelperState.Installed),
                Ide("rider", LaunchAppKind.JetBrains, "Rider 2026.3", $@"{home}\AppData\Local\Programs\Rider\bin\rider64.exe",
                    "2026.3", LaunchHelperState.Missing)
            ],
            HostOs.MacOS =>
            [
                Terminal(LaunchAppIds.MacTerminal, "Terminal", "/System/Applications/Utilities/Terminal.app"),
                Terminal(LaunchAppIds.Iterm2, "iTerm2", "/Applications/iTerm.app"),
                Terminal(LaunchAppIds.Ghostty, "Ghostty", "/Applications/Ghostty.app"),
                Ide(LaunchAppIds.VsCode, LaunchAppKind.VsCode, "Visual Studio Code",
                    "/Applications/Visual Studio Code.app", "1.106.2", LaunchHelperState.Installed),
                Ide("webstorm", LaunchAppKind.JetBrains, "WebStorm 2026.3", "/Applications/WebStorm.app", "2026.3",
                    LaunchHelperState.Missing)
            ],
            _ =>
            [
                Terminal(LaunchAppIds.LinuxTerminal, "kitty", "/usr/bin/kitty"),
                Terminal("foot", "foot", "/usr/bin/foot"),
                Ide(LaunchAppIds.VsCode, LaunchAppKind.VsCode, "Visual Studio Code", "/usr/bin/code", "1.106.2",
                    LaunchHelperState.Installed),
                Ide("webstorm", LaunchAppKind.JetBrains, "WebStorm 2026.3",
                    $"{home}/.local/share/JetBrains/Toolbox/apps/webstorm/bin/webstorm", "2026.3",
                    LaunchHelperState.Missing)
            ]
        };
    }

    private static FoundApp Terminal(string id, string name, string path)
    {
        return new FoundApp(new LaunchApp(id, LaunchAppKind.Terminal, name, path));
    }

    private static FoundApp Ide(string id, LaunchAppKind kind, string name, string path, string version,
        LaunchHelperState helper)
    {
        return new FoundApp(new LaunchApp(id, kind, name, path, null, version, helper));
    }
}
