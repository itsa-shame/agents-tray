using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Commands;

namespace AgentsToolkit.Core.Tests.Services.Launch;

public class ClaudeCommandTests
{
    private const string Claude = @"C:\Users\user\.local\bin\claude.exe";

    [Fact]
    public void The_main_account_clears_any_inherited_token()
    {
        var spec = ClaudeCommand.For(Claude, @"D:\Projects", "main", null);

        Assert.Equal(Claude, spec.FileName);
        Assert.Empty(spec.Arguments);
        Assert.Equal(@"D:\Projects", spec.WorkingDirectory);
        Assert.True(spec.Environment.ContainsKey(ClaudeCommand.TokenVariable));
        Assert.Null(spec.Environment[ClaudeCommand.TokenVariable]);
        Assert.Equal("main", spec.Environment[ClaudeCommand.AccountVariable]);
    }

    [Fact]
    public void Another_account_runs_on_its_folder_clears_any_inherited_token_and_can_resume()
    {
        const string folder = @"C:\Users\user\AppData\Local\AgentsToolkit\claude\work";
        var spec = ClaudeCommand.For(Claude, @"D:\Projects", "work", "abc-123", folder);

        Assert.Equal(["--resume", "abc-123"], spec.Arguments);
        Assert.Equal(folder, spec.Environment[ClaudeCommand.ConfigDirVariable]);
        Assert.Null(spec.Environment[ClaudeCommand.TokenVariable]);
        Assert.Equal("work", spec.Environment[ClaudeCommand.AccountVariable]);
    }

    [Fact]
    public void Variables_a_parent_claude_session_injected_are_dropped_but_user_settings_stay()
    {
        var current = new[]
        {
            "CLAUDECODE", "CLAUDE_PID", "CLAUDE_CODE_CHILD_SESSION", "CLAUDE_CODE_SESSION_ID",
            "CLAUDE_CODE_MESSAGING_TOKEN",
            "CLAUDE_CODE_USE_BEDROCK", "CLAUDE_CONFIG_DIR", "PATH", "AGENTS_TOOLKIT_ACCOUNT"
        };
        var persistent = new HashSet<string> { "CLAUDE_CODE_USE_BEDROCK", "PATH" };

        var dropped = ClaudeCommand.InheritedSessionVariables(current, persistent.Contains);

        Assert.Equal(
            [
                "CLAUDECODE", "CLAUDE_PID", "CLAUDE_CODE_CHILD_SESSION", "CLAUDE_CODE_SESSION_ID",
                "CLAUDE_CODE_MESSAGING_TOKEN"
            ],
            dropped);
    }

    [Fact]
    public void Another_account_without_its_folder_is_an_error()
    {
        Assert.Throws<ArgumentException>(() => ClaudeCommand.For(Claude, @"D:\Projects", "work", null));
    }

    [Fact]
    public void Inherited_session_variables_are_dropped_only_on_windows()
    {
        string[] names = ["CLAUDECODE", "CLAUDE_CODE_SESSION_ID", "PATH"];

        Assert.Empty(ClaudeCommand.VariablesToDrop(HostOs.MacOS, names));
        Assert.Empty(ClaudeCommand.VariablesToDrop(HostOs.Linux, names));
        if (OperatingSystem.IsWindows())
        {
            Assert.Contains("CLAUDECODE", ClaudeCommand.VariablesToDrop(HostOs.Windows, names));
            Assert.DoesNotContain("PATH", ClaudeCommand.VariablesToDrop(HostOs.Windows, names));
        }
    }
}