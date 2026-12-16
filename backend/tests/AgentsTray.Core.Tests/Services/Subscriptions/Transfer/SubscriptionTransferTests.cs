using System.Text.Json.Nodes;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer;
using AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;
using AgentsTray.Core.Services.Subscriptions.Transfer.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer.Codex;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer;

/// <summary>Skills, rules, MCP servers and the instructions copied between folders of different agents.</summary>
public class SubscriptionTransferTests
{
    private static readonly TransferKind[] All =
        [TransferKind.Skills, TransferKind.Rules, TransferKind.Servers, TransferKind.Instructions];

    private const string Skill = "---\nname: review\ndescription: Reviews a change\n---\n\nRead the diff.\n";

    [Fact]
    public void A_skill_a_rule_a_server_and_the_instructions_go_round_the_three_agents_and_come_back()
    {
        using var dir = new TempDir();
        var claude = Claude(dir, "claude", "c1");
        dir.Write(Path.Combine("claude", "skills", "review", "SKILL.md"), Skill);
        dir.Write(Path.Combine("claude", "skills", "review", "checklist.md"), "- tests\n");
        dir.Write(Path.Combine("claude", "rules", "api.md"), "---\npaths:\n  - \"src/api/**\"\n---\n\nValidate input.\n");
        dir.Write(Path.Combine("claude", ".claude.json"),
            """{ "mcpServers": { "files": { "type": "stdio", "command": "npx", "args": ["-y", "files"], "env": {} } } }""");
        dir.Write(Path.Combine("claude", "CLAUDE.md"), "Be brief.\n");
        var codex = Codex(dir, "codex", "x1");
        var agy = Agy(dir, "agy", "a1");
        var back = Claude(dir, "back", "c2");

        var first = SubscriptionTransfer.Apply([claude], codex, All, dir.Combine("backup"));
        SubscriptionTransfer.Apply([codex], agy, All, dir.Combine("backup"));
        SubscriptionTransfer.Apply([agy], back, All, dir.Combine("backup"));

        Assert.Equal(
        [
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, "c1"),
            new TransferChange(TransferKind.Rules, "api", SyncChangeKind.Added, "c1")
                { Notes = [new TransferNote(TransferNoteKind.ScopeLost)] },
            new TransferChange(TransferKind.Servers, "files", SyncChangeKind.Added, "c1"),
            new TransferChange(TransferKind.Instructions, "", SyncChangeKind.Added, "c1")
        ], first.Changes);
        Assert.Null(first.BackupFolder);
        Assert.Contains("Applies to files matching: `src/api/**`", File.ReadAllText(dir.Combine("codex", "AGENTS.md")));
        Assert.StartsWith("Be brief.\n", File.ReadAllText(dir.Combine("codex", "AGENTS.md")));
        Assert.Contains("[mcp_servers.files]\ncommand = 'npx'\nargs = ['-y', 'files']",
            File.ReadAllText(dir.Combine("codex", "config.toml")));
        Assert.Equal("---\ntrigger: glob\nglobs: \"src/api/**\"\n---\n\nValidate input.\n",
            File.ReadAllText(dir.Combine("agy", "config", "rules", "api.md")));
        Assert.Equal("Be brief.\n", File.ReadAllText(dir.Combine("agy", "GEMINI.md")));

        Assert.Equal(Skill, File.ReadAllText(dir.Combine("back", "skills", "review", "SKILL.md")));
        Assert.Equal("- tests\n", File.ReadAllText(dir.Combine("back", "skills", "review", "checklist.md")));
        Assert.Equal("---\npaths:\n  - \"src/api/**\"\n---\n\nValidate input.\n",
            File.ReadAllText(dir.Combine("back", "rules", "api.md")));
        Assert.Equal("Be brief.\n", File.ReadAllText(dir.Combine("back", "CLAUDE.md")));
        var server = JsonNode.Parse(File.ReadAllText(dir.Combine("back", ".claude.json")))!["mcpServers"]!["files"]!;
        Assert.Equal("""{"type":"stdio","command":"npx","args":["-y","files"],"env":{}}""", server.ToJsonString());
    }

    [Fact]
    public void A_second_transfer_changes_nothing()
    {
        using var dir = new TempDir();
        var claude = Claude(dir, "claude", "c1");
        dir.Write(Path.Combine("claude", "skills", "review", "SKILL.md"), Skill);
        dir.Write(Path.Combine("claude", "rules", "style.md"), "Use tabs.\n");
        dir.Write(Path.Combine("claude", "CLAUDE.md"), "Be brief.\n");
        var codex = Codex(dir, "codex", "x1");
        SubscriptionTransfer.Apply([claude], codex, All, dir.Combine("backup"));

        Assert.Empty(SubscriptionTransfer.Preview([claude], codex, All).Changes);
        Assert.Empty(SubscriptionTransfer.Apply([claude], codex, All, dir.Combine("backup")).Changes);
        Assert.False(Directory.Exists(dir.Combine("backup")));
    }

    [Fact]
    public void What_has_the_same_name_is_replaced_after_a_backup_and_the_target_s_own_stays()
    {
        using var dir = new TempDir();
        var claude = Claude(dir, "claude", "c1");
        dir.Write(Path.Combine("claude", "skills", "review", "SKILL.md"), Skill);
        dir.Write(Path.Combine("claude", "rules", "style.md"), "Use tabs.\n");
        var agy = Agy(dir, "agy", "a1");
        dir.Write(Path.Combine("agy", "config", "skills", "review", "SKILL.md"), "the target's version");
        dir.Write(Path.Combine("agy", "config", "skills", "own", "SKILL.md"), "the target's own");
        dir.Write(Path.Combine("agy", "config", "rules", "own.md"), "---\ntrigger: always_on\n---\n\nOwn rule.\n");
        var backup = dir.Combine("backup");

        var preview = SubscriptionTransfer.Preview([claude], agy, [TransferKind.Skills, TransferKind.Rules]);
        var report = SubscriptionTransfer.Apply([claude], agy, [TransferKind.Skills, TransferKind.Rules], backup);

        Assert.Equal(
        [
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Replaced, "c1"),
            new TransferChange(TransferKind.Rules, "style", SyncChangeKind.Added, "c1")
        ], preview.Changes);
        Assert.Null(preview.BackupFolder);
        Assert.Equal(preview.Changes, report.Changes);
        Assert.Equal(backup, report.BackupFolder);
        Assert.Equal(Skill, File.ReadAllText(dir.Combine("agy", "config", "skills", "review", "SKILL.md")));
        Assert.Equal("the target's version",
            File.ReadAllText(Path.Combine(backup, "config", "skills", "review", "SKILL.md")));
        Assert.Equal("the target's own", File.ReadAllText(dir.Combine("agy", "config", "skills", "own", "SKILL.md")));
        Assert.True(File.Exists(dir.Combine("agy", "config", "rules", "own.md")));
    }

    [Fact]
    public void Of_two_sources_with_one_name_the_first_is_taken_and_the_report_says_so()
    {
        using var dir = new TempDir();
        var claude = Claude(dir, "claude", "c1");
        dir.Write(Path.Combine("claude", "skills", "review", "SKILL.md"), "claude's");
        dir.Write(Path.Combine("claude", "skills", "plan", "SKILL.md"), "plan");
        var codex = Codex(dir, "codex", "x1");
        dir.Write(Path.Combine("codex", "skills", "review", "SKILL.md"), "codex's");
        dir.Write(Path.Combine("codex", "skills", "lint", "SKILL.md"), "lint");
        var agy = Agy(dir, "agy", "a1");

        var report = SubscriptionTransfer.Apply([codex, claude], agy, [TransferKind.Skills], dir.Combine("backup"));

        Assert.Equal(
        [
            new TransferChange(TransferKind.Skills, "lint", SyncChangeKind.Added, "x1"),
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, "x1"),
            new TransferChange(TransferKind.Skills, "plan", SyncChangeKind.Added, "c1"),
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, "c1")
            {
                Skipped = true, Notes = [new TransferNote(TransferNoteKind.Shadowed, "x1")]
            }
        ], report.Changes);
        Assert.Equal("codex's", File.ReadAllText(dir.Combine("agy", "config", "skills", "review", "SKILL.md")));
    }

    [Fact]
    public void A_new_folder_keeps_what_it_has_and_takes_the_rest()
    {
        using var dir = new TempDir();
        var claude = Claude(dir, "claude", "c1");
        dir.Write(Path.Combine("claude", "skills", "review", "SKILL.md"), "claude's");
        dir.Write(Path.Combine("claude", "skills", "plan", "SKILL.md"), "plan");
        var codex = Codex(dir, "codex", "x1");
        dir.Write(Path.Combine("codex", "skills", "review", "SKILL.md"), "from the master");

        var report = SubscriptionTransfer.Apply([claude], codex, [TransferKind.Skills], dir.Combine("backup"),
            replaces: false);

        Assert.Equal([new TransferChange(TransferKind.Skills, "plan", SyncChangeKind.Added, "c1")], report.Changes);
        Assert.Null(report.BackupFolder);
        Assert.Equal("from the master", File.ReadAllText(dir.Combine("codex", "skills", "review", "SKILL.md")));
    }

    [Fact]
    public void What_the_target_cannot_have_and_what_is_left_out_is_not_written()
    {
        using var dir = new TempDir();
        var claude = Claude(dir, "claude", "c1");
        dir.Write(Path.Combine("claude", ".claude.json"),
            """
            { "mcpServers": {
                "feed": { "type": "sse", "url": "https://mcp.example.com/sse" },
                "ai-memory": { "type": "stdio", "command": "C:\\Data\\memory\\ai-memory.exe", "args": [], "env": {} },
                "docs": { "type": "http", "url": "https://mcp.example.com/mcp" }
            } }
            """);
        var codex = Codex(dir, "codex", "x1");

        var report = SubscriptionTransfer.Apply([claude], codex, [TransferKind.Servers], dir.Combine("backup"),
            item => item.Name == "ai-memory");

        Assert.Equal(
        [
            new TransferChange(TransferKind.Servers, "docs", SyncChangeKind.Added, "c1"),
            new TransferChange(TransferKind.Servers, "feed", SyncChangeKind.Added, "c1")
            {
                Skipped = true, Notes = [new TransferNote(TransferNoteKind.Unsupported)]
            }
        ], report.Changes);
        var config = File.ReadAllText(dir.Combine("codex", "config.toml"));
        Assert.Contains("[mcp_servers.docs]", config);
        Assert.DoesNotContain("feed", config);
        Assert.DoesNotContain("ai-memory", config);
    }

    [Fact]
    public void A_skill_the_target_syncs_with_its_account_stays_and_the_report_says_so()
    {
        using var dir = new TempDir();
        var codex = Codex(dir, "codex", "x1");
        dir.Write(Path.Combine("codex", "skills", "review", "SKILL.md"), "codex's");
        var claude = Claude(dir, "claude", "c1");
        dir.Write(Path.Combine("claude", "skills", "review", "SKILL.md"), "from the account");
        dir.Write(Path.Combine("claude", "skills", "review", ".bucket-1"), "");

        var report = SubscriptionTransfer.Apply([codex], claude, [TransferKind.Skills], dir.Combine("backup"));

        Assert.Equal(
        [
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, "x1")
            {
                Skipped = true, Notes = [new TransferNote(TransferNoteKind.Protected)]
            }
        ], report.Changes);
        Assert.Equal("from the account", File.ReadAllText(dir.Combine("claude", "skills", "review", "SKILL.md")));
        Assert.False(Directory.Exists(dir.Combine("backup")));
    }

    [Fact]
    public void Only_the_kinds_asked_for_are_copied()
    {
        using var dir = new TempDir();
        var claude = Claude(dir, "claude", "c1");
        dir.Write(Path.Combine("claude", "skills", "review", "SKILL.md"), Skill);
        dir.Write(Path.Combine("claude", "CLAUDE.md"), "Be brief.\n");
        var codex = Codex(dir, "codex", "x1");

        SubscriptionTransfer.Apply([claude], codex, [TransferKind.Skills], dir.Combine("backup"));

        Assert.True(File.Exists(dir.Combine("codex", "skills", "review", "SKILL.md")));
        Assert.False(File.Exists(dir.Combine("codex", "AGENTS.md")));
    }

    private static TransferFolder Claude(TempDir dir, string folder, string id)
    {
        // Not the main folder: its .claude.json is inside it.
        return new TransferFolder(id, dir.Combine(folder), ClaudePortable.Stores(new ClaudePaths(dir.Combine("main"))));
    }

    private static TransferFolder Codex(TempDir dir, string folder, string id)
    {
        return new TransferFolder(id, dir.Combine(folder), CodexPortable.Stores());
    }

    private static TransferFolder Agy(TempDir dir, string folder, string id)
    {
        return new TransferFolder(id, dir.Combine(folder), AgyPortable.Stores());
    }
}
