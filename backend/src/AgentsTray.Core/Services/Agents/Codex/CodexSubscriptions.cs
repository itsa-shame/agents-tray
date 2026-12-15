using AgentsTray.Core.Services.Subscriptions.Folders;
using AgentsTray.Core.Services.Subscriptions.Sync;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Agents.Codex;

/// <summary>What a Codex subscription's folder (its CODEX_HOME) can take from another's.</summary>
public sealed class CodexSubscriptions(CodexPaths main) : FolderSubscriptions
{
    /// <summary>config.toml: model, MCP servers, trusted projects, sandbox and approval settings.</summary>
    public static readonly SeedItem Config = new("codex-config", "config.toml", false);

    /// <summary>AGENTS.md: the global instructions.</summary>
    public static readonly SeedItem Instructions = new("codex-instructions", "AGENTS.md", false);

    /// <summary>skills/ without .system, which Codex writes itself.</summary>
    public static readonly SeedItem Skills = new("codex-skills", "skills", true, ".system");

    public static readonly SeedItem Prompts = new("codex-prompts", "prompts", true);

    public static readonly SeedItem Rules = new("codex-rules", "rules", true);

    public override string MainFolder => main.Home;

    public override IReadOnlyList<SyncItem> Items { get; } =
    [
        new FileSyncItem(Config), new FileSyncItem(Instructions), new TreeSyncItem(Skills), new TreeSyncItem(Prompts),
        new TreeSyncItem(Rules)
    ];
}
