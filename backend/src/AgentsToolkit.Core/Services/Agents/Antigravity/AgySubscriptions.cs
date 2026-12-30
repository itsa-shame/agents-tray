using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using AgentsToolkit.Core.Services.Subscriptions.Sync;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Agents.Antigravity;

/// <summary>
///     What an Antigravity subscription's folder (its --gemini_dir) can take from another's. Its settings.json always gets
///     the app's status-line command, so the card learns its state and limits.
/// </summary>
public sealed class AgySubscriptions(AntigravityPaths main) : FolderSubscriptions
{
    /// <summary>antigravity-cli/settings.json: trusted folders, model and other CLI settings.</summary>
    public static readonly SeedItem Settings = new("agy-settings", Path.Combine("antigravity-cli", "settings.json"),
        false);

    /// <summary>config/mcp_config.json: the MCP servers.</summary>
    public static readonly SeedItem McpServers = new("agy-mcp", Path.Combine("config", "mcp_config.json"), false);

    public override string MainFolder => main.GeminiDir;

    public override IReadOnlyList<SyncItem> Items { get; } =
        [new FileSyncItem(Settings), new PartsKeptSyncItem(McpServers, new ToolsEntryJsonParts("mcpServers"))];

    /// <summary>The settings; the MCP servers are the shared toolkit's.</summary>
    protected override IReadOnlyList<SyncItem> ItemsBesideToolkit { get; } = [new FileSyncItem(Settings)];

    /// <summary>
    ///     The app's status line for the CLI beside the running app (<paramref name="cli" />): a status line of the app's
    ///     own copied from another folder is replaced by it (an older CLI would not record the folder), one of the user's
    ///     own stays.
    /// </summary>
    protected override void Prepare(string folder, TrayCli cli)
    {
        var command = AgySettingsEditor.CommandFor(cli.Os, cli.Path);
        StatusLineSetting.Ensure(new AntigravityPaths(folder).SettingsFile,
            existing => AgySettingsEditor.WithStatusLine(existing, command));
    }
}
