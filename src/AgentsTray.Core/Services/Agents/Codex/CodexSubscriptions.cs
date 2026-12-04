using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Subscriptions.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Folders;
using AgentsTray.Core.Services.Subscriptions.Models;

namespace AgentsTray.Core.Services.Agents.Codex;

/// <summary>What a new Codex subscription's folder (its CODEX_HOME) can start with, from the main Codex folder.</summary>
public sealed class CodexSubscriptions(CodexPaths main) : IAgentSubscriptions
{
    /// <summary>config.toml: model, MCP servers, trusted projects, sandbox and approval settings.</summary>
    public static readonly SeedItem Config = new("codex-config", "config.toml", false);

    /// <summary>AGENTS.md: the global instructions.</summary>
    public static readonly SeedItem Instructions = new("codex-instructions", "AGENTS.md", false);

    /// <summary>skills/ without .system, which Codex writes itself.</summary>
    public static readonly SeedItem Skills = new("codex-skills", "skills", true, ".system");

    public static readonly SeedItem Prompts = new("codex-prompts", "prompts", true);

    public static readonly SeedItem Rules = new("codex-rules", "rules", true);

    public string MainFolder => main.Home;

    public IReadOnlyList<SeedItem> SeedItems { get; } = [Config, Instructions, Skills, Prompts, Rules];

    public IReadOnlyList<SeedItem> SeedChoices()
    {
        return FolderSeed.Available(main.Home, SeedItems);
    }

    public IReadOnlyList<SeedItem> Seed(string folder, IReadOnlyCollection<SeedItem> items, TrayCli cli)
    {
        return FolderSeed.Create(main.Home, folder, SeedItems, items);
    }
}