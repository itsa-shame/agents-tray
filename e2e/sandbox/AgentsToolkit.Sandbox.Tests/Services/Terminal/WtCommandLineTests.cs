using AgentsToolkit.Sandbox.Services.Terminal.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.Terminal;

public class WtCommandLineTests
{
    [Fact]
    public void The_apps_command_line_gives_the_window_folder_and_program()
    {
        var line = WtCommandLine.Parse([
            "-w", "new", "new-tab", "-d", @"C:\Users\user", @"C:\Program Files\Agents Toolkit\agents-toolkit-cli.exe", "run",
            "--account", "main"
        ]);

        Assert.Equal("new", line.Window);
        Assert.Equal(@"C:\Users\user", line.Folder);
        Assert.Null(line.Title);
        Assert.Equal(@"C:\Program Files\Agents Toolkit\agents-toolkit-cli.exe", line.Program);
        Assert.Equal(["run", "--account", "main"], line.Arguments);
    }

    [Fact]
    public void A_tab_in_the_last_window_with_a_title_and_the_short_subcommand()
    {
        var line = WtCommandLine.Parse(["-w", "0", "nt", "--title", "Claude", "-d", @"D:\Projects\site", "claude.exe"]);

        Assert.Equal("0", line.Window);
        Assert.Equal("Claude", line.Title);
        Assert.Equal(@"D:\Projects\site", line.Folder);
        Assert.Equal("claude.exe", line.Program);
        Assert.Empty(line.Arguments);
    }

    [Fact]
    public void Without_a_program_there_is_nothing_to_start()
    {
        Assert.Null(WtCommandLine.Parse(["-w", "new", "new-tab", "-d", @"C:\x"]).Program);
        Assert.Null(WtCommandLine.Parse([]).Program);
    }
}
