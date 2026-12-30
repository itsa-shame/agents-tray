using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Core.Services.StatusLine.Models;

namespace AgentsToolkit.Core.Tests.Services.StatusLine;

public class StatusLineFileTests
{
    private const string Helper = "/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli";

    [Fact]
    public void Creates_a_missing_settings_file_without_a_backup()
    {
        using var dir = new TempDir();
        var file = StatusLineFile.Claude(dir.Combine(".claude", "settings.json"), Helper);

        Assert.Equal(StatusLineOutcome.Added, file.Install());

        Assert.Equal($"\"{Helper}\" statusline", CommandIn(file.SettingsPath));
        Assert.Empty(Backups(dir, ".claude"));
    }

    [Fact]
    public void Adds_to_an_existing_file_and_backs_the_old_one_up_once()
    {
        using var dir = new TempDir();
        const string existing = """{ "theme": "dark" }""";
        var file = StatusLineFile.Claude(dir.Write(Path.Combine(".claude", "settings.json"), existing), Helper);

        Assert.Equal(StatusLineOutcome.Added, file.Install());
        Assert.Equal(StatusLineOutcome.AlreadySet, file.Install());

        Assert.Equal("dark", (string?)JsonNode.Parse(File.ReadAllText(file.SettingsPath))!["theme"]);
        var backup = Assert.Single(Backups(dir, ".claude"));
        Assert.Equal(existing, File.ReadAllText(backup));
    }

    [Fact]
    public void Leaves_a_status_line_of_someone_else_alone()
    {
        using var dir = new TempDir();
        const string existing = """{ "statusLine": { "type": "command", "command": "~/bin/my-line" } }""";
        var file = StatusLineFile.Claude(dir.Write(Path.Combine(".claude", "settings.json"), existing), Helper);

        Assert.Equal(StatusLineOutcome.Conflict, file.Install());

        Assert.Equal(existing, File.ReadAllText(file.SettingsPath));
        Assert.Empty(Backups(dir, ".claude"));
    }

    [Fact]
    public void Replaces_the_helper_at_an_older_path()
    {
        using var dir = new TempDir();
        const string existing =
            """{ "statusLine": { "type": "command", "command": "/opt/old/agents-toolkit-cli statusline" } }""";
        var file = StatusLineFile.Claude(dir.Write(Path.Combine(".claude", "settings.json"), existing), Helper);

        Assert.Equal(StatusLineOutcome.Added, file.Install());

        Assert.Equal($"\"{Helper}\" statusline", CommandIn(file.SettingsPath));
    }

    [Fact]
    public void Removes_only_its_own_status_line()
    {
        using var dir = new TempDir();
        var missing = StatusLineFile.Claude(dir.Combine("none", "settings.json"), Helper);
        var foreign = StatusLineFile.Claude(
            dir.Write(Path.Combine("foreign", "settings.json"),
                """{ "statusLine": { "type": "command", "command": "my-line" } }"""), Helper);
        var own = StatusLineFile.Claude(dir.Write(Path.Combine("own", "settings.json"), """{ "theme": "dark" }"""),
            Helper);
        own.Install();

        Assert.Equal(StatusLineRemoval.NoFile, missing.Uninstall());
        Assert.Equal(StatusLineRemoval.NotOurs, foreign.Uninstall());
        Assert.Equal(StatusLineRemoval.Removed, own.Uninstall());

        Assert.Null(JsonNode.Parse(File.ReadAllText(own.SettingsPath))!["statusLine"]);
        Assert.Equal("dark", (string?)JsonNode.Parse(File.ReadAllText(own.SettingsPath))!["theme"]);
        Assert.False(File.Exists(missing.SettingsPath));
    }

    [Fact]
    public void Antigravity_keeps_its_own_status_line_below_and_quotes_for_sh()
    {
        using var dir = new TempDir();
        var file = StatusLineFile.Antigravity(dir.Combine(".gemini", "antigravity-cli", "settings.json"), HostOs.MacOS,
            Helper);

        Assert.Equal(StatusLineOutcome.Added, file.Install());

        var block = JsonNode.Parse(File.ReadAllText(file.SettingsPath))!["statusLine"]!;
        Assert.Equal($"'{Helper}' statusline --agent antigravity", (string?)block["command"]);
        Assert.True((bool?)block["stack_with_default"]);
    }

    [Fact]
    public void A_settings_file_that_is_not_json_is_left_unchanged()
    {
        using var dir = new TempDir();
        var file = StatusLineFile.Claude(dir.Write(Path.Combine(".claude", "settings.json"), "{ not json"), Helper);

        Assert.Throws<FormatException>(() => file.Install());

        Assert.Equal("{ not json", File.ReadAllText(file.SettingsPath));
        Assert.Empty(Backups(dir, ".claude"));
    }

    private static string? CommandIn(string settingsPath)
    {
        return (string?)JsonNode.Parse(File.ReadAllText(settingsPath))!["statusLine"]!["command"];
    }

    private static string[] Backups(TempDir dir, string folder)
    {
        return Directory.Exists(dir.Combine(folder))
            ? Directory.GetFiles(dir.Combine(folder), "settings.json.bak-agents-toolkit-*")
            : [];
    }
}