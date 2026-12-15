using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Tests.Services.Launch;

public class TerminalCommandTests
{
    private const string Cli = @"C:\Users\user\AppData\Local\Programs\AgentsTray\agents-tray-cli.exe";
    private const string ResumeId = "aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee";
    private static readonly WindowsTerminalCommands Wt = new();

    [Fact]
    public void A_mac_agent_s_window_closes_by_its_tty_once_nothing_runs_in_it()
    {
        var spec = MacTerminalCommands.CloseWhenDone("/dev/ttys004");

        Assert.Equal(MacTerminalCommands.OsaScript, spec.FileName);
        Assert.Equal("/dev/ttys004", spec.Arguments[^1]);
        Assert.Contains("set n to count of (processes of t)", spec.Arguments);
        Assert.Contains("tell application \"Terminal\" to close window id wid", spec.Arguments);
    }

    [Theory]
    [InlineData("ttys004")]
    [InlineData("/dev/pts/2")]
    [InlineData("/dev/ttys004\" & quit")]
    [InlineData("")]
    public void Closing_takes_a_Terminal_device_only(string tty)
    {
        Assert.Throws<ArgumentException>(() => MacTerminalCommands.CloseWhenDone(tty));
    }

    [Fact]
    public void Opens_a_new_window_running_the_cli_in_the_folder()
    {
        var spec = Wt.ForAgent(new LaunchRequest(@"D:\Projects", "main", null), Cli, TerminalTarget.NewWindow);

        Assert.Equal("wt.exe", spec.FileName);
        Assert.Equal(["-w", "new", "new-tab", "-d", @"D:\Projects", Cli, "run", "--account", "main"], spec.Arguments);
        Assert.Empty(spec.Environment);
    }

    [Fact]
    public void Resumes_a_session_in_a_new_tab_when_asked()
    {
        var spec = Wt.ForAgent(new LaunchRequest(@"D:\Projects\my site", "work", ResumeId), Cli, TerminalTarget.NewTab);

        Assert.Equal(
            ["-w", "0", "new-tab", "-d", @"D:\Projects\my site", Cli, "run", "--account", "work", "--resume", ResumeId],
            spec.Arguments);
    }

    [Theory]
    [InlineData("relative\\path", "main", null)]
    [InlineData(@"D:\semi;colon", "main", null)]
    [InlineData(@"D:\quote""d", "main", null)]
    [InlineData(@"D:\Projects", "Bad Id", null)]
    [InlineData(@"D:\Projects", "main", "../evil")]
    public void Refuses_requests_wt_would_misread(string folder, string account, string? resume)
    {
        Assert.Throws<ArgumentException>(() =>
            Wt.ForAgent(new LaunchRequest(folder, account, resume), Cli, TerminalTarget.NewWindow));
    }

    [Fact]
    public void Setup_token_runs_through_the_cli_in_its_own_window_that_waits_for_Enter()
    {
        const string claude = @"C:\Users\user\.local\bin\claude.exe";
        var spec = Wt.ForSetupToken(claude, Cli, @"C:\Users\user");

        Assert.Equal(
            ["-w", "new", "new-tab", "-d", @"C:\Users\user", Cli, "setup-token", "--claude", claude],
            spec.Arguments);
        Assert.Throws<ArgumentException>(() => Wt.ForSetupToken(@"claude.exe", Cli, @"C:\Users\user"));
        Assert.Throws<ArgumentException>(() => Wt.ForSetupToken(@"D:\a;b\claude.exe", Cli, @"C:\Users\user"));
    }

    [Fact]
    public void Macos_runs_a_quoted_shell_command_in_terminal_app()
    {
        var spec = new MacTerminalCommands().ForAgent(
            new LaunchRequest("/Users/user/Projects/it's mine", "work", ResumeId),
            "/Users/user/Library/Application Support/AgentsTray/bin/agents-tray-cli", TerminalTarget.NewTab);

        Assert.Equal("/usr/bin/osascript", spec.FileName);
        Assert.Contains("do script (item 1 of argv)", spec.Arguments);
        Assert.Equal(
            MacTerminalCommands.ClearScreen + " && cd '/Users/user/Projects/it'\\''s mine' && exec '/Users/user/Library/Application Support/AgentsTray/bin/agents-tray-cli' "
            + $"'run' '--account' 'work' '--resume' '{ResumeId}'",
            spec.Arguments[^1]);
    }

    [Fact]
    public void Macos_setup_token_can_leave_claude_to_the_login_shell()
    {
        var mac = new MacTerminalCommands();
        const string cli = "/Users/user/Library/Application Support/AgentsTray/bin/agents-tray-cli";

        Assert.Equal(MacTerminalCommands.ClearScreen + " && cd '/Users/user' && 'claude' setup-token",
            mac.ForSetupToken(MacTerminalCommands.BareClaude, cli, "/Users/user").Arguments[^1]);
        Assert.Equal(MacTerminalCommands.ClearScreen + " && cd '/Users/user' && '/opt/homebrew/bin/claude' setup-token",
            mac.ForSetupToken("/opt/homebrew/bin/claude", cli, "/Users/user").Arguments[^1]);
        Assert.Throws<ArgumentException>(() => mac.ForSetupToken("relative/claude", cli, "/Users/user"));
        Assert.Throws<ArgumentException>(() =>
            mac.ForAgent(new LaunchRequest(@"D:\Projects", "main", null), "/x/cli", TerminalTarget.NewWindow));
    }

    [Fact]
    public void Linux_starts_the_cli_directly_with_the_folder_as_an_argument()
    {
        var spec = new LinuxTerminalCommands("alacritty").ForAgent(
            new LaunchRequest("/home/user/Projects/site", "main", null),
            "/home/user/.local/lib/agents-tray/agents-tray-cli", TerminalTarget.NewWindow);

        Assert.Equal("alacritty", spec.FileName);
        Assert.Equal(
            [
                "-e", "/home/user/.local/lib/agents-tray/agents-tray-cli", "run", "--cwd", "/home/user/Projects/site",
                "--account", "main"
            ],
            spec.Arguments);
        Assert.Equal("/home/user/Projects/site", spec.WorkingDirectory);

        const string cli = "/home/user/.local/lib/agents-tray/agents-tray-cli";
        var setup = new LinuxTerminalCommands("kitty").ForSetupToken("/home/user/.local/bin/claude", cli, "/home/user");
        Assert.Equal([cli, "setup-token", "--claude", "/home/user/.local/bin/claude"], setup.Arguments);
        Assert.Equal("/home/user", setup.WorkingDirectory);
        Assert.Equal(["--", cli, "setup-token", "--claude", "/home/user/.local/bin/claude"],
            new LinuxTerminalCommands("gnome-terminal").ForSetupToken("/home/user/.local/bin/claude", cli, "/home/user")
                .Arguments);
    }

    [Theory]
    [InlineData("xdg-terminal-exec", new string[0])]
    [InlineData("kitty", new string[0])]
    [InlineData("/usr/bin/gnome-terminal", new[] { "--" })]
    [InlineData("wezterm", new[] { "start", "--" })]
    [InlineData("xfce4-terminal", new[] { "-x" })]
    [InlineData("ghostty", new[] { "-e" })]
    public void Linux_terminals_take_commands_their_own_way(string terminal, string[] prefix)
    {
        Assert.Equal(prefix, LinuxTerminals.CommandPrefix(terminal));
    }

    [Fact]
    public void Linux_terminal_choice_prefers_config_then_xdg_then_terminal_variable()
    {
        Assert.Equal("foot", LinuxTerminals.Resolve(" foot ", "kitty", _ => true));
        Assert.Equal("xdg-terminal-exec", LinuxTerminals.Resolve(null, "kitty", _ => true));
        Assert.Equal("kitty", LinuxTerminals.Resolve(null, "kitty", name => name != "xdg-terminal-exec"));
        Assert.Equal("konsole", LinuxTerminals.Resolve(null, null, name => name == "konsole"));
        Assert.Equal(LinuxTerminals.Fallback, LinuxTerminals.Resolve(null, null, _ => false));
    }

    [Fact]
    public void Path_lookup_finds_programs_by_name_or_full_path()
    {
        if (OperatingSystem.IsWindows()) return; // Linux-only: PATH entries are split at ':'.

        using var bin = new TempDir();
        var program = bin.Write("foot", "");

        Assert.True(LinuxTerminals.IsOnPath("foot", "/nowhere:" + bin.Path));
        Assert.False(LinuxTerminals.IsOnPath("kitty", bin.Path));
        Assert.False(LinuxTerminals.IsOnPath("/nowhere/foot", null));
        Assert.True(Path.IsPathRooted(program));
    }

    [Fact]
    public void Each_os_gets_its_terminal_and_file_manager()
    {
        Assert.IsType<WindowsTerminalCommands>(TerminalCommands.For(HostOs.Windows));
        Assert.IsType<MacTerminalCommands>(TerminalCommands.For(HostOs.MacOS));
        Assert.Equal("foot", Assert.IsType<LinuxTerminalCommands>(TerminalCommands.For(HostOs.Linux, "foot")).Terminal);
        Assert.Equal(LinuxTerminals.Fallback,
            Assert.IsType<LinuxTerminalCommands>(TerminalCommands.For(HostOs.Linux)).Terminal);

        Assert.Equal("explorer.exe", FolderCommand.For(HostOs.Windows, @"D:\x").FileName);
        Assert.Equal(["/Users/user"], FolderCommand.For(HostOs.MacOS, "/Users/user").Arguments);
        Assert.Equal("xdg-open", FolderCommand.For(HostOs.Linux, "/home/user").FileName);
    }

    [Fact]
    public void Shell_quoting_keeps_every_value_one_word()
    {
        Assert.Equal("'plain'", ShellQuote.Posix("plain"));
        Assert.Equal("'a'\\''b $HOME `x`'", ShellQuote.Posix("a'b $HOME `x`"));
        Assert.Equal("'a' 'b c'", ShellQuote.Join(["a", "b c"]));
    }

    [Theory]
    [InlineData(HostOs.Windows, @"D:\x", true)]
    [InlineData(HostOs.Windows, "D:/x", true)]
    [InlineData(HostOs.Windows, @"\\server\share", true)]
    [InlineData(HostOs.Windows, @"D:x", false)]
    [InlineData(HostOs.Windows, "/x", false)]
    [InlineData(HostOs.MacOS, "/Users/user", true)]
    [InlineData(HostOs.Linux, "relative", false)]
    [InlineData(HostOs.Linux, @"D:\x", false)]
    public void Full_paths_follow_the_target_os(HostOs os, string path, bool expected)
    {
        Assert.Equal(expected, Host.IsFullPath(os, path));
    }
}