using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using AgentsToolkit.Core.Services.Subscriptions.Sync;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Agents.Claude;

/// <summary>
///     What a Claude subscription's folder (its CLAUDE_CONFIG_DIR) can take from another's: settings, instructions, rules,
///     skills, agents, commands, output styles and the MCP servers of .claude.json, which sits beside the main folder
///     (<see cref="ClaudePaths.GlobalConfigFile" />) and inside any other. Skills synced from claude.ai (a
///     <c>.bucket-*</c> file inside) and the skills' <c>.trash</c> belong to the account's own sync and are left alone.
///     Its settings.json always gets the app's status line, so the card learns its limits.
/// </summary>
public sealed class ClaudeSubscriptions(ClaudePaths main) : FolderSubscriptions
{
    /// <summary>settings.json: permissions, hooks, model, environment, the status line.</summary>
    public static readonly SeedItem Settings = new("claude-settings", "settings.json", false);

    /// <summary>CLAUDE.md: the instructions for every project.</summary>
    public static readonly SeedItem Instructions = new("claude-instructions", "CLAUDE.md", false);

    public static readonly SeedItem Rules = new("claude-rules", "rules", true);

    /// <summary>skills/ without .trash and without the skills synced from claude.ai.</summary>
    public static readonly SeedItem Skills = new("claude-skills", "skills", true, ".trash");

    public static readonly SeedItem Agents = new("claude-agents", "agents", true);

    public static readonly SeedItem Commands = new("claude-commands", "commands", true);

    public static readonly SeedItem OutputStyles = new("claude-output-styles", "output-styles", true);

    /// <summary>The <c>mcpServers</c> of .claude.json: the MCP servers of every project.</summary>
    public static readonly SeedItem McpServers = new("claude-mcp", ".claude.json", false);

    private const string McpServersKey = "mcpServers";
    private const string SyncedSkillMarker = ".bucket-*";

    public override string MainFolder => main.ConfigDir;

    public override IReadOnlyList<SyncItem> Items { get; } =
    [
        new FileSyncItem(Settings), new FileSyncItem(Instructions), new TreeSyncItem(Rules),
        new TreeSyncItem(Skills, child => IsSyncedSkill(child) || ToolsSkill.IsOwnFolder(child)), new TreeSyncItem(Agents), new TreeSyncItem(Commands),
        new TreeSyncItem(OutputStyles),
        new JsonKeySyncItem(McpServers, McpServersKey, main.GlobalConfigFileOf, new ToolsEntryJsonParts(null))
    ];

    /// <summary>The settings, the instructions, the commands and the output styles: the rest is the shared toolkit's.</summary>
    protected override IReadOnlyList<SyncItem> ItemsBesideToolkit =>
        Items.Where(item => item.Seed.Key != Rules.Key && item.Seed.Key != Skills.Key && item.Seed.Key != Agents.Key &&
                            item.Seed.Key != McpServers.Key)
            .ToList();

    /// <summary>
    ///     The app's status line for the CLI beside the running app (<paramref name="cli" />) where the settings have
    ///     none; one of the user's own stays.
    /// </summary>
    protected override void Prepare(string folder, TrayCli cli)
    {
        var command = ClaudeSettingsEditor.CommandFor(cli.Path);
        StatusLineSetting.Ensure(Path.Combine(folder, Settings.RelativePath),
            existing => ClaudeSettingsEditor.WithStatusLine(existing, command));
    }

    /// <summary>A skill folder the account's own sync with claude.ai keeps.</summary>
    public static bool IsSyncedSkill(FileSystemInfo child)
    {
        return child is DirectoryInfo skill && skill.EnumerateFiles(SyncedSkillMarker).Any();
    }
}
