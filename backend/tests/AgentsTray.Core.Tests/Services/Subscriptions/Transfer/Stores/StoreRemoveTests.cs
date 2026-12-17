using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;
using AgentsTray.Core.Services.Subscriptions.Transfer.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer.Codex;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Stores;

/// <summary>Each store takes one entry out and leaves every other one, the shared toolkit's removals.</summary>
public class StoreRemoveTests
{
    [Fact]
    public void A_claude_rule_in_a_subfolder_is_found_replaced_in_place_and_removed_with_its_empty_folder()
    {
        using var dir = new TempDir();
        var rules = Store(ClaudePortable.Stores(new ClaudePaths(dir.Combine("main"))), TransferKind.Rules);
        dir.Write(Path.Combine("home", "rules", "frontend", "react.md"), "Хуки только.\n");
        dir.Write(Path.Combine("home", "rules", "style.md"), "Табы.\n");

        Assert.True(rules.Has(dir.Combine("home"), "frontend-react"));
        rules.Write(dir.Combine("home"), new PortableRule("frontend-react", "Хуки и тесты.\n", []));
        var written = File.ReadAllText(dir.Combine("home", "rules", "frontend", "react.md"));
        rules.Remove(dir.Combine("home"), "frontend-react");

        Assert.Equal("Хуки и тесты.\n", written);
        Assert.False(File.Exists(dir.Combine("home", "rules", "frontend-react.md")));
        Assert.False(Directory.Exists(dir.Combine("home", "rules", "frontend")));
        Assert.True(File.Exists(dir.Combine("home", "rules", "style.md")));
    }

    [Fact]
    public void A_codex_rule_leaves_the_block_and_the_last_one_takes_the_block_with_it()
    {
        using var dir = new TempDir();
        var rules = Store(CodexPortable.Stores(), TransferKind.Rules);
        dir.Write("AGENTS.md", "Мой текст.\n");
        rules.Write(dir.Path, new PortableRule("api", "Проверяй ввод.\n", []));
        rules.Write(dir.Path, new PortableRule("db", "Только миграции.\n", []));

        rules.Remove(dir.Path, "api");
        var oneLeft = File.ReadAllText(dir.Combine("AGENTS.md"));
        rules.Remove(dir.Path, "db");

        Assert.DoesNotContain("Проверяй ввод.", oneLeft, StringComparison.Ordinal);
        Assert.Contains("Только миграции.", oneLeft, StringComparison.Ordinal);
        Assert.Equal("Мой текст.\n", File.ReadAllText(dir.Combine("AGENTS.md")));
    }

    [Fact]
    public void An_mcp_server_leaves_its_file_and_the_rest_of_the_file_stays()
    {
        using var dir = new TempDir();
        var claude = Store(ClaudePortable.Stores(new ClaudePaths(dir.Combine("main"))), TransferKind.Servers);
        var codex = Store(CodexPortable.Stores(), TransferKind.Servers);
        dir.Write(Path.Combine("claude", ".claude.json"),
            """{ "theme": "dark", "mcpServers": { "a": { "command": "x" }, "b": { "command": "y" } } }""");
        dir.Write(Path.Combine("codex", "config.toml"),
            "model = \"gpt-5.5\"\n\n[mcp_servers.a]\ncommand = \"x\"\n\n[mcp_servers.a.env]\nK = \"v\"\n\n[mcp_servers.b]\ncommand = \"y\"\n");

        claude.Remove(dir.Combine("claude"), "a");
        codex.Remove(dir.Combine("codex"), "a");

        Assert.Equal(["b"], claude.Read(dir.Combine("claude")).Select(item => item.Name));
        Assert.Contains("\"theme\": \"dark\"", File.ReadAllText(dir.Combine("claude", ".claude.json")), StringComparison.Ordinal);
        Assert.Equal("model = \"gpt-5.5\"\n\n[mcp_servers.b]\ncommand = \"y\"\n", File.ReadAllText(dir.Combine("codex", "config.toml")));
    }

    [Fact]
    public void An_antigravity_agent_in_its_own_folder_leaves_with_the_folder()
    {
        using var dir = new TempDir();
        var agents = Store(AgyPortable.Stores(), TransferKind.Agents);
        dir.Write(Path.Combine("config", "agents", "own", "agent.md"), "---\nname: own\ndescription: Своя папка\n---\nX.\n");
        dir.Write(Path.Combine("config", "agents", "flat.md"), "---\nname: flat\ndescription: Файл\n---\nY.\n");

        agents.Remove(dir.Path, "own");

        Assert.False(Directory.Exists(dir.Combine("config", "agents", "own")));
        Assert.Equal(["flat"], agents.Read(dir.Path).Select(item => item.Name));
    }

    [Fact]
    public void A_skill_leaves_and_one_synced_from_claude_ai_stays()
    {
        using var dir = new TempDir();
        var skills = Store(ClaudePortable.Stores(new ClaudePaths(dir.Combine("main"))), TransferKind.Skills);
        dir.Write(Path.Combine("skills", "mine", "SKILL.md"), "---\nname: mine\ndescription: Моя\n---\n");
        dir.Write(Path.Combine("skills", "synced", "SKILL.md"), "---\nname: synced\ndescription: С сайта\n---\n");
        dir.Write(Path.Combine("skills", "synced", ".bucket-1_2"), "");

        skills.Remove(dir.Path, "mine");
        skills.Remove(dir.Path, "synced");

        Assert.False(Directory.Exists(dir.Combine("skills", "mine")));
        Assert.True(Directory.Exists(dir.Combine("skills", "synced")));
    }

    private static IPortableStore Store(
        IReadOnlyList<IPortableStore> stores, TransferKind kind)
    {
        return stores.Single(store => store.Kind == kind);
    }
}
