using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Tests.Services.Launch.Apps;

public class TerminalAppsTests
{
    private static readonly Machine AnyMachine = new("/home/user", "/home/user/.local/share", "/home/user/.config", "/opt");

    [Fact]
    public void Linux_lists_its_system_terminal_once_by_its_full_path_then_the_other_emulators()
    {
        string? OnPath(string program)
        {
            return program is "xdg-terminal-exec" or "kitty" ? "/usr/bin/" + program : null;
        }

        var apps = TerminalApps.Find(HostOs.Linux, AnyMachine, OnPath, "xdg-terminal-exec",
            new Dictionary<string, string> { ["kitty"] = "kitty" }).Select(found => found.App).ToList();

        Assert.Equal([LaunchAppIds.LinuxTerminal, "kitty"], apps.Select(app => app.Id));
        Assert.Equal("/usr/bin/xdg-terminal-exec", apps[0].Path);
        Assert.Equal("xdg-terminal-exec", apps[0].Name);
        Assert.Equal("utilities-terminal", apps[0].Icon);
        Assert.Equal("kitty", apps[1].Icon);
    }

    [Fact]
    public void The_system_terminal_is_listed_even_when_windows_terminal_is_missing()
    {
        var apps = TerminalApps.Find(HostOs.Windows, AnyMachine, _ => null, "", new Dictionary<string, string>())
            .Select(found => found.App).ToList();

        Assert.Equal(LaunchAppIds.WindowsTerminal, apps[0].Id);
        Assert.Equal("wt.exe", apps[0].Path);
        Assert.Equal(LaunchAppIds.WindowsTerminal, TerminalApps.SystemId(HostOs.Windows));
    }
}
