using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Tests.Services.Launch.Terminals;

public class AppTerminalsTests
{
    private const string WinCli = @"C:\Users\user\AppData\Local\Programs\AgentsToolkit\agents-toolkit-cli.exe";
    private const string WinFolder = @"D:\Projects\site";
    private const string MacCli = "/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli";
    private const string MacFolder = "/Users/user/Projects/site";

    private static LaunchApp App(string id, string path)
    {
        return new LaunchApp(id, LaunchAppKind.Terminal, id, path);
    }

    [Fact]
    public void Windows_terminals_run_the_cli_in_the_folder()
    {
        var request = new LaunchRequest(WinFolder, "work", null);
        string[] run = [WinCli, "run", "--cwd", WinFolder, "--account", "work"];

        var console = AppTerminals.ForAgent(HostOs.Windows, App(LaunchAppIds.Console, @"C:\Windows\System32\conhost.exe"),
            request, WinCli, "/bin/zsh");
        var wezterm = AppTerminals.ForAgent(HostOs.Windows,
            App(LaunchAppIds.WezTerm, @"C:\Program Files\WezTerm\wezterm-gui.exe"), request, WinCli, "/bin/zsh");
        var alacritty = AppTerminals.ForAgent(HostOs.Windows,
            App(LaunchAppIds.Alacritty, @"C:\Program Files\Alacritty\alacritty.exe"), request, WinCli, "/bin/zsh");

        Assert.Equal(["--", .. run], console.Arguments);
        Assert.Equal(["start", "--cwd", WinFolder, "--", .. run], wezterm.Arguments);
        Assert.Equal(["--working-directory", WinFolder, "-e", .. run], alacritty.Arguments);
        Assert.All(new[] { console, wezterm, alacritty }, spec => Assert.Equal(WinFolder, spec.WorkingDirectory));
    }

    [Fact]
    public void Mac_terminals_start_the_cli_through_the_login_shell()
    {
        var request = new LaunchRequest(MacFolder, "work", null);

        var kitty = AppTerminals.ForAgent(HostOs.MacOS, App(LaunchAppIds.Kitty, "/Applications/kitty.app"), request,
            MacCli, "/bin/zsh");
        var ghostty = AppTerminals.ForAgent(HostOs.MacOS, App(LaunchAppIds.Ghostty, "/Applications/Ghostty.app"),
            request, MacCli, "/opt/homebrew/bin/fish");

        Assert.Equal(Path.Combine("/Applications/kitty.app", "Contents", "MacOS", "kitty"), kitty.FileName);
        Assert.Equal(["--single-instance", "--directory", MacFolder, "/bin/zsh", "-l", "-c"], kitty.Arguments.Take(6));
        Assert.Contains("exec '/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli' 'run' '--cwd'",
            kitty.Arguments[^1]);
        Assert.Equal(MacTerminalCommands.Open, ghostty.FileName);
        Assert.Equal(["-na", "/Applications/Ghostty.app", "--args", $"--working-directory={MacFolder}", "-e",
            "/opt/homebrew/bin/fish", "-l", "-c"], ghostty.Arguments.Take(8));
    }

    [Fact]
    public void Iterm2_types_the_command_into_a_new_window_s_shell()
    {
        var spec = AppTerminals.ForAgent(HostOs.MacOS, App(LaunchAppIds.Iterm2, "/Applications/iTerm.app"),
            new LaunchRequest(MacFolder, "work", null), MacCli, "/bin/zsh");

        Assert.Equal(MacTerminalCommands.OsaScript, spec.FileName);
        Assert.Contains("tell current session of w to write text (item 1 of argv)", spec.Arguments);
        Assert.StartsWith(MacTerminalCommands.ClearScreen + " && cd '/Users/user/Projects/site' && exec ", spec.Arguments[^1]);
    }

    [Fact]
    public void A_terminal_of_another_os_or_a_relative_path_is_refused()
    {
        var request = new LaunchRequest(WinFolder, "work", null);

        Assert.False(AppTerminals.Handles(HostOs.Windows, LaunchAppIds.Iterm2));
        Assert.Throws<ArgumentException>(() =>
            AppTerminals.ForAgent(HostOs.Windows, App(LaunchAppIds.Iterm2, @"C:\iTerm.exe"), request, WinCli, "/bin/zsh"));
        Assert.Throws<ArgumentException>(() =>
            AppTerminals.ForAgent(HostOs.Windows, App(LaunchAppIds.WezTerm, "wezterm-gui.exe"), request, WinCli, "/bin/zsh"));
    }
}
