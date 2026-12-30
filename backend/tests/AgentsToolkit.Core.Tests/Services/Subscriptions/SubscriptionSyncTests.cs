using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Subscriptions.Abstractions;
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

    [Theory]
    [InlineData("claude")]
    [InlineData("codex")]
    [InlineData("antigravity")]
    public void The_tray_s_own_server_with_its_token_is_never_copied_and_the_target_keeps_its_own(string agent)
    {
        using var dir = new TempDir();
        var (subscriptions, main, item, file) = McpOf(agent, dir);
        var (work, other) = (dir.Combine("work"), dir.Combine("other"));
        dir.Write(Path.Combine(main, file(main)), Servers(agent, "docs-mcp", "atk_main"));
        dir.Write(Path.Combine(work, file(work)), Servers(agent, "docs-mcp", "atk_work"));

        Assert.Empty(subscriptions.Compare(main, work, [item]));

        // A folder without the entry, laid out by hand: the same servers still, and nothing to sync.
        var plain = dir.Combine("plain");
        dir.Write(Path.Combine(plain, file(plain)), agent == "codex"
            ? "model = 'x'\n\n[mcp_servers.docs]\ncommand = 'docs-mcp'\n"
            : "{ \"mcpServers\":\n{\"docs\": {\"command\": \"docs-mcp\"}} }");
        Assert.Empty(subscriptions.Compare(main, plain, [item]));

        File.WriteAllText(Path.Combine(work, file(work)), Servers(agent, "old-mcp", "atk_work"));
        subscriptions.Mirror(main, work, [item], dir.Combine("backup"), Cli);
        subscriptions.Seed(main, other, [item], Cli);

        var synced = File.ReadAllText(Path.Combine(work, file(work)));
        Assert.Contains("docs-mcp", synced, StringComparison.Ordinal);
        Assert.Contains("atk_work", synced, StringComparison.Ordinal);
        Assert.DoesNotContain("atk_main", synced, StringComparison.Ordinal);
        var seeded = File.ReadAllText(Path.Combine(other, file(other)));
        Assert.Contains("docs-mcp", seeded, StringComparison.Ordinal);
        Assert.DoesNotContain("agents-toolkit-cli.exe mcp", seeded, StringComparison.Ordinal);
        Assert.DoesNotContain("atk_", seeded, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("claude")]
    [InlineData("codex")]
    public void The_tray_s_own_skill_is_never_copied_nor_removed(string agent)
    {
        using var dir = new TempDir();
        var (subscriptions, main, _, _) = McpOf(agent, dir);
        var item = agent == "codex" ? CodexSubscriptions.Skills : ClaudeSubscriptions.Skills;
        var (work, other) = (dir.Combine("work"), dir.Combine("other"));
        ToolsSkill.Apply(Path.Combine(main, "skills"), true);
        dir.Write(Path.Combine(main, "skills", "review", "SKILL.md"), "review");

        subscriptions.Seed(main, other, [item], Cli);
        Assert.Equal(["review"], Directory.GetDirectories(Path.Combine(other, "skills")).Select(Path.GetFileName));

        ToolsSkill.Apply(Path.Combine(work, "skills"), true);
        subscriptions.Mirror(other, work, [item], dir.Combine("backup"), Cli);
        Assert.True(File.Exists(Path.Combine(work, "skills", "agents-toolkit", "SKILL.md")));
        Assert.Empty(subscriptions.Compare(main, work, [item]));
    }

    /// <summary>The agent's copies, its main folder, the item with its MCP servers and where that item's file is in a folder.</summary>
    private static (IAgentSubscriptions Subscriptions, string Main, SeedItem Item, Func<string, string> File) McpOf(
        string agent, TempDir dir)
    {
        switch (agent)
        {
            case "claude":
                var claude = ClaudePaths.Resolve(null, dir.Path);
                Directory.CreateDirectory(claude.ConfigDir);
                return (new ClaudeSubscriptions(claude), claude.ConfigDir, ClaudeSubscriptions.McpServers,
                    claude.GlobalConfigFileOf);
            case "codex":
                var codex = new CodexPaths(dir.Combine(".codex"));
                return (new CodexSubscriptions(codex), codex.Home, CodexSubscriptions.Config, _ => "config.toml");
            default:
                var agy = new AntigravityPaths(dir.Combine(".gemini"));
                return (new AgySubscriptions(agy), agy.GeminiDir, AgySubscriptions.McpServers,
                    _ => Path.Combine("config", "mcp_config.json"));
        }
    }

    /// <summary>A server of the user's and the tray's own with a token.</summary>
    private static string Servers(string agent, string command, string token)
    {
        return agent == "codex"
            ? $"model = 'x'\n\n[mcp_servers.docs]\ncommand = '{command}'\n\n[mcp_servers.agents-toolkit]\n" +
              $"command = '{Cli.Path}'\nenv = {{ AGENTS_TOOLKIT_TOKEN = '{token}' }}\n"
            : new JsonObject
            {
                ["mcpServers"] = new JsonObject
                {
                    ["docs"] = new JsonObject { ["command"] = command },
                    ["agents-toolkit"] = new JsonObject
                        { ["command"] = Cli.Path, ["env"] = new JsonObject { ["AGENTS_TOOLKIT_TOKEN"] = token } }
                }
            }.ToJsonString();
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
