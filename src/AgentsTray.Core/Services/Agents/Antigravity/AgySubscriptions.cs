using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.StatusLine.Editors;
using AgentsTray.Core.Services.StatusLine.Models;
using AgentsTray.Core.Services.Subscriptions.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Folders;
using AgentsTray.Core.Services.Subscriptions.Models;

namespace AgentsTray.Core.Services.Agents.Antigravity;

/// <summary>
///     What a new Antigravity subscription's folder (its --gemini_dir) can start with, from the main one (~/.gemini). Its
///     settings.json always gets the app's status-line command, so the card learns its state and limits.
/// </summary>
public sealed class AgySubscriptions(AntigravityPaths main) : IAgentSubscriptions
{
    /// <summary>antigravity-cli/settings.json: trusted folders, model and other CLI settings.</summary>
    public static readonly SeedItem Settings = new("agy-settings", Path.Combine("antigravity-cli", "settings.json"),
        false);

    /// <summary>config/mcp_config.json: the MCP servers.</summary>
    public static readonly SeedItem McpServers = new("agy-mcp", Path.Combine("config", "mcp_config.json"), false);

    public string MainFolder => main.GeminiDir;

    public IReadOnlyList<SeedItem> SeedItems { get; } = [Settings, McpServers];

    public IReadOnlyList<SeedItem> SeedChoices()
    {
        return FolderSeed.Available(main.GeminiDir, SeedItems);
    }

    /// <summary>
    ///     The items, then the app's status line for the CLI beside the running app (<paramref name="cli" />): a status
    ///     line of the app's own copied from the main folder is replaced by it (an older CLI would not record the folder),
    ///     one of the user's own stays.
    /// </summary>
    public IReadOnlyList<SeedItem> Seed(string folder, IReadOnlyCollection<SeedItem> items, TrayCli cli)
    {
        var copied = FolderSeed.Create(main.GeminiDir, folder, SeedItems, items);
        EnsureStatusLine(new AntigravityPaths(folder).SettingsFile, AgySettingsEditor.CommandFor(cli.Os, cli.Path));
        return copied;
    }

    /// <summary>Sets the app's status line, keeping the other settings; a status line of the user's own stays.</summary>
    private static void EnsureStatusLine(string settingsFile, string command)
    {
        var existing = File.Exists(settingsFile) ? SharedFile.ReadAllText(settingsFile) : null;
        string json;
        StatusLineOutcome outcome;
        try
        {
            (json, outcome) =
                AgySettingsEditor.WithStatusLine(string.IsNullOrWhiteSpace(existing) ? null : existing, command);
        }
        catch (FormatException error)
        {
            throw new IOException($"{settingsFile} is not valid JSON: {error.Message}", error);
        }

        if (outcome == StatusLineOutcome.Added)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
            SharedFile.WriteAllTextAtomic(settingsFile, json);
        }
    }
}