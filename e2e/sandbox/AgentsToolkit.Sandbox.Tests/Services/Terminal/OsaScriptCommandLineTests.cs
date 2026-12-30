using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Terminal.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.Terminal;

public class OsaScriptCommandLineTests
{
    [Fact]
    public void Terminal_s_do_script_gives_the_shell_command_s_folder_program_and_arguments()
    {
        var request = OsaScriptCommandLine.Parse([
            "-e", "on run argv", "-e", "tell application \"Terminal\"", "-e", "activate",
            "-e", "do script (item 1 of argv)", "-e", "end tell", "-e", "end run",
            "cd '/Users/user/my site' && exec '/Users/user/Applications/Agents Toolkit.app/Contents/MacOS/agents-toolkit-cli' 'run' '--account' 'it'\\''s'"
        ]);

        Assert.True(request.RunsInTerminal);
        Assert.False(request.ClosesWhenDone);
        var (folder, program, arguments) = OsaScriptCommandLine.ShellCommand(request.Argv[0]);
        Assert.Equal("/Users/user/my site", folder);
        Assert.Equal("/Users/user/Applications/Agents Toolkit.app/Contents/MacOS/agents-toolkit-cli", program);
        Assert.Equal(["run", "--account", "it's"], arguments);
    }

    [Fact]
    public void The_screen_clear_before_the_command_is_passed_over()
    {
        var (folder, program, arguments) = OsaScriptCommandLine.ShellCommand(
            @"printf '\033[H\033[2J\033[3J' && cd '/Users/user/site' && exec '/Users/user/bin/agents-toolkit-cli' 'run'");

        Assert.Equal("/Users/user/site", folder);
        Assert.Equal("/Users/user/bin/agents-toolkit-cli", program);
        Assert.Equal(["run"], arguments);
    }

    [Fact]
    public void A_command_without_cd_or_exec_has_no_folder()
    {
        var (folder, program, arguments) = OsaScriptCommandLine.ShellCommand("'/Users/user/.local/bin/claude' auth login");

        Assert.Null(folder);
        Assert.Equal("/Users/user/.local/bin/claude", program);
        Assert.Equal(["auth", "login"], arguments);
    }

    [Fact]
    public void The_closing_variant_and_the_permission_probe_are_told_apart()
    {
        Assert.True(OsaScriptCommandLine.Parse(["-e", "set t to do script (item 1 of argv)", "-e",
            "tell application \"Terminal\" to close window id w", "cd '/tmp' && exec '/bin/true'"]).ClosesWhenDone);
        var probe = OsaScriptCommandLine.Parse(["-e", "tell application id targetId to count windows",
            "com.apple.Terminal"]);
        Assert.True(probe.ProbesPermission);
        Assert.False(probe.RunsInTerminal);
        Assert.Equal(["com.apple.Terminal"], probe.Argv);
    }

    [Theory]
    [InlineData("a 'b c' d", new[] { "a", "b c", "d" })]
    [InlineData("'it'\\''s'", new[] { "it's" })]
    [InlineData("\"say \\\"hi\\\"\" x\\ y", new[] { "say \"hi\"", "x y" })]
    [InlineData("  ", new string[0])]
    public void Shell_words_split_as_sh_does(string line, string[] words)
    {
        Assert.Equal(words, ShellWords.Split(line));
    }
}
