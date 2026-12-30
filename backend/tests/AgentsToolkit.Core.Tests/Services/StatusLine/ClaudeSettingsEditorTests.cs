using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Core.Services.StatusLine.Models;

namespace AgentsToolkit.Core.Tests.Services.StatusLine;

public class ClaudeSettingsEditorTests
{
    private const string Command = "C:/Users/user/AppData/Local/Programs/AgentsToolkit/agents-toolkit-cli.exe statusline";

    private const string Existing = """
                                    {
                                      "theme": "dark",
                                      "attribution": {
                                        "commit": ""
                                      }
                                    }
                                    """;

    [Fact]
    public void Adds_the_status_line_and_keeps_everything_else_in_order()
    {
        var (json, outcome) = ClaudeSettingsEditor.WithStatusLine(Existing, Command);

        Assert.Equal(StatusLineOutcome.Added, outcome);
        var root = JsonNode.Parse(json)!.AsObject();
        Assert.Equal(["theme", "attribution", "statusLine"], root.Select(p => p.Key));
        Assert.Equal("command", (string?)root["statusLine"]!["type"]);
        Assert.Equal(Command, (string?)root["statusLine"]!["command"]);
        Assert.Equal("dark", (string?)root["theme"]);
    }

    [Fact]
    public void Is_idempotent()
    {
        var (once, _) = ClaudeSettingsEditor.WithStatusLine(Existing, Command);
        var (twice, outcome) = ClaudeSettingsEditor.WithStatusLine(once, Command);

        Assert.Equal(StatusLineOutcome.AlreadySet, outcome);
        Assert.Equal(once, twice);
    }

    [Fact]
    public void Never_replaces_someone_elses_status_line()
    {
        var other = """{"statusLine":{"type":"command","command":"~/.claude/statusline.sh"}}""";

        var (json, outcome) = ClaudeSettingsEditor.WithStatusLine(other, Command);

        Assert.Equal(StatusLineOutcome.Conflict, outcome);
        Assert.Equal(other, json);
    }

    [Fact]
    public void Updates_its_own_status_line_after_the_app_moved()
    {
        var old = """{"statusLine":{"type":"command","command":"D:/old/agents-toolkit-cli.exe statusline"}}""";

        var (json, outcome) = ClaudeSettingsEditor.WithStatusLine(old, Command);

        Assert.Equal(StatusLineOutcome.Added, outcome);
        Assert.Equal(Command, (string?)JsonNode.Parse(json)!["statusLine"]!["command"]);
    }

    [Fact]
    public void Starts_a_settings_file_when_there_is_none()
    {
        var (json, outcome) = ClaudeSettingsEditor.WithStatusLine(null, Command);

        Assert.Equal(StatusLineOutcome.Added, outcome);
        Assert.Equal(Command, (string?)JsonNode.Parse(json)!["statusLine"]!["command"]);
    }

    [Fact]
    public void Keeps_non_ascii_text_readable()
    {
        var (json, _) = ClaudeSettingsEditor.WithStatusLine("""{"note":"привет"}""", Command);
        Assert.Contains("привет", json);
    }

    [Fact]
    public void Removes_only_its_own_status_line()
    {
        var (installed, _) = ClaudeSettingsEditor.WithStatusLine(Existing, Command);

        var (removed, wasRemoved) = ClaudeSettingsEditor.WithoutStatusLine(installed, Command);
        Assert.True(wasRemoved);
        Assert.Null(JsonNode.Parse(removed)!["statusLine"]);

        var other = """{"statusLine":{"type":"command","command":"mine.sh"}}""";
        Assert.False(ClaudeSettingsEditor.WithoutStatusLine(other, Command).Removed);
    }

    [Fact]
    public void A_settings_file_that_is_not_an_object_is_an_error()
    {
        Assert.Throws<FormatException>(() => ClaudeSettingsEditor.WithStatusLine("[1,2]", Command));
        Assert.Throws<FormatException>(() => ClaudeSettingsEditor.WithStatusLine("{oops", Command));
    }

    [Theory]
    [InlineData(@"C:\Users\user\AppData\Local\Programs\AgentsToolkit\agents-toolkit-cli.exe",
        "C:/Users/user/AppData/Local/Programs/AgentsToolkit/agents-toolkit-cli.exe statusline")]
    [InlineData(@"C:\Program Files\x\agents-toolkit-cli.exe", "\"C:/Program Files/x/agents-toolkit-cli.exe\" statusline")]
    public void Builds_a_command_git_bash_can_run(string exe, string expected)
    {
        Assert.Equal(expected, ClaudeSettingsEditor.CommandFor(exe));
    }
}