using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Tests.Services.Subscriptions;

/// <summary>Copies between subscription folders: a new folder's seed and a mirror with the master.</summary>
public class SubscriptionSyncTests
{
    private static readonly TrayCli Cli = new(HostOs.Windows, @"C:\Programs\AgentsToolkit\agents-toolkit-cli.exe");

    [Fact]
    public void A_mirror_adds_replaces_and_removes_and_backs_up_what_it_replaced_or_removed()
    {
        using var dir = new TempDir();
        var master = dir.Combine("master");
        var work = dir.Combine("work");
        dir.Write(Path.Combine("master", "AGENTS.md"), "new rules");
        dir.Write(Path.Combine("master", "skills", "review", "SKILL.md"), "review v2");
        dir.Write(Path.Combine("master", "skills", "plan", "SKILL.md"), "plan");
        dir.Write(Path.Combine("work", "AGENTS.md"), "old rules");
        dir.Write(Path.Combine("work", "skills", "review", "SKILL.md"), "review v1");
        dir.Write(Path.Combine("work", "skills", "gone", "SKILL.md"), "gone");
        dir.Write(Path.Combine("work", "skills", ".system", "builtin", "SKILL.md"), "codex's own");
        var codex = new CodexSubscriptions(new CodexPaths(master));
        var backup = dir.Combine("backup");

        var preview = codex.Compare(master, work, [CodexSubscriptions.Instructions, CodexSubscriptions.Skills]);
        var report = codex.Mirror(master, work, [CodexSubscriptions.Instructions, CodexSubscriptions.Skills], backup,
            Cli);

        Assert.Equal(
        [
            new SyncChange("codex-instructions", "AGENTS.md", SyncChangeKind.Replaced),
            new SyncChange("codex-skills", "skills/plan/SKILL.md", SyncChangeKind.Added),
            new SyncChange("codex-skills", "skills/review/SKILL.md", SyncChangeKind.Replaced),
            new SyncChange("codex-skills", "skills/gone/SKILL.md", SyncChangeKind.Removed)
        ], preview);
        Assert.Equal(preview, report.Changes);
        Assert.Equal(backup, report.BackupFolder);
        Assert.Equal("new rules", File.ReadAllText(Path.Combine(work, "AGENTS.md")));
        Assert.Equal("review v2", File.ReadAllText(Path.Combine(work, "skills", "review", "SKILL.md")));
        Assert.False(Directory.Exists(Path.Combine(work, "skills", "gone")));
        Assert.True(File.Exists(Path.Combine(work, "skills", ".system", "builtin", "SKILL.md")));
        Assert.Equal("old rules", File.ReadAllText(Path.Combine(backup, "AGENTS.md")));
        Assert.Equal("gone", File.ReadAllText(Path.Combine(backup, "skills", "gone", "SKILL.md")));
        Assert.Empty(codex.Compare(master, work, [CodexSubscriptions.Instructions, CodexSubscriptions.Skills]));
    }

    [Fact]
    public void Nothing_to_change_backs_up_nothing()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("master", "AGENTS.md"), "same");
        dir.Write(Path.Combine("work", "AGENTS.md"), "same");
        var codex = new CodexSubscriptions(new CodexPaths(dir.Combine("master")));

        var report = codex.Mirror(dir.Combine("master"), dir.Combine("work"), [CodexSubscriptions.Instructions],
            dir.Combine("backup"), Cli);

        Assert.Empty(report.Changes);
        Assert.Null(report.BackupFolder);
        Assert.False(Directory.Exists(dir.Combine("backup")));
    }

    [Fact]
    public void A_claude_folder_takes_the_master_s_items_and_the_mcp_servers_beside_the_main_folder()
    {
        using var dir = new TempDir();
        var main = ClaudePaths.Resolve(null, dir.Path);
        dir.Write(Path.Combine(".claude", "CLAUDE.md"), "be brief");
        dir.Write(Path.Combine(".claude", "rules", "sql.md"), "lowercase");
        dir.Write(Path.Combine(".claude", "skills", "mine", "SKILL.md"), "mine");
        dir.Write(Path.Combine(".claude", "skills", "synced", "SKILL.md"), "from claude.ai");
        dir.Write(Path.Combine(".claude", "skills", "synced", ".bucket-1_2"), "");
        dir.Write(Path.Combine(".claude", "skills", ".trash", "old", "SKILL.md"), "old");
        dir.Write(".claude.json",
            """{"oauthAccount":{"emailAddress":"user@example.com"},"mcpServers":{"docs":{"command":"docs-mcp"}}}""");
        var claude = new ClaudeSubscriptions(main);
        var team = dir.Combine("data", "claude", "team");

        var copied = claude.Seed(main.ConfigDir, team,
            [ClaudeSubscriptions.Instructions, ClaudeSubscriptions.Rules, ClaudeSubscriptions.Skills,
                ClaudeSubscriptions.McpServers], Cli);

        Assert.Equal([ClaudeSubscriptions.Instructions, ClaudeSubscriptions.Rules, ClaudeSubscriptions.Skills,
            ClaudeSubscriptions.McpServers], copied);
        Assert.Equal("lowercase", File.ReadAllText(Path.Combine(team, "rules", "sql.md")));
        Assert.True(File.Exists(Path.Combine(team, "skills", "mine", "SKILL.md")));
        Assert.False(Directory.Exists(Path.Combine(team, "skills", "synced")));
        Assert.False(Directory.Exists(Path.Combine(team, "skills", ".trash")));
        var config = JsonNode.Parse(File.ReadAllText(Path.Combine(team, ".claude.json")))!.AsObject();
        Assert.Equal("docs-mcp", config["mcpServers"]!["docs"]!["command"]!.GetValue<string>());
        Assert.Null(config["oauthAccount"]);
        Assert.Contains("agents-toolkit-cli", File.ReadAllText(Path.Combine(team, "settings.json")));
    }

    [Fact]
    public void A_mirror_of_the_mcp_servers_keeps_the_rest_of_claude_json()
    {
        using var dir = new TempDir();
        var main = ClaudePaths.Resolve(null, dir.Path);
        Directory.CreateDirectory(main.ConfigDir);
        dir.Write(".claude.json", """{"mcpServers":{"docs":{"command":"docs-mcp"}}}""");
        var team = dir.Combine("team");
        dir.Write(Path.Combine("team", ".claude.json"),
            """{"oauthAccount":{"accountUuid":"11111111-2222-4333-8444-555555555555"},"mcpServers":{"old":{}}}""");
        var claude = new ClaudeSubscriptions(main);

        var report = claude.Mirror(main.ConfigDir, team, [ClaudeSubscriptions.McpServers], dir.Combine("backup"), Cli);

        Assert.Equal([new SyncChange("claude-mcp", ".claude.json › mcpServers", SyncChangeKind.Replaced)],
            report.Changes);
        var config = JsonNode.Parse(File.ReadAllText(Path.Combine(team, ".claude.json")))!.AsObject();
        Assert.NotNull(config["mcpServers"]!["docs"]);
        Assert.Null(config["mcpServers"]!["old"]);
        Assert.NotNull(config["oauthAccount"]);
        Assert.Contains("\"old\"", File.ReadAllText(Path.Combine(dir.Combine("backup"), ".claude.json.mcpServers.json")));
    }

    [Fact]
    public void Offers_the_claude_items_the_source_has()
    {
        using var dir = new TempDir();
        var main = ClaudePaths.Resolve(null, dir.Path);
        dir.Write(Path.Combine(".claude", "settings.json"), "{}");
        dir.Write(Path.Combine(".claude", "agents", "reviewer.md"), "agent");

        Assert.Equal([ClaudeSubscriptions.Settings, ClaudeSubscriptions.Agents],
            new ClaudeSubscriptions(main).SeedChoices());
    }
}
