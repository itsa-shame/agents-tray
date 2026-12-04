using AgentsTray.Core.IO;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Settings;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Accounts;

/// <summary>A Codex subscription and the Codex folder (CODEX_HOME) its login, sessions and history live in.</summary>
public sealed record CodexHome(string AccountId, CodexPaths Paths);

/// <summary>An Antigravity subscription and the folder (--gemini_dir) its login, conversations and settings live in.</summary>
public sealed record AntigravityHome(string AccountId, AntigravityPaths Paths);

public static class CodexHomes
{
    /// <summary>The main subscription's folder (Codex's own) first, then one per other Codex subscription.</summary>
    public static IReadOnlyList<CodexHome> For(AccountsState accounts, CodexPaths main, AppPaths app)
    {
        return accounts.Of(AgentKind.Codex)
            .OrderByDescending(account => account.IsMain)
            .Select(account => new CodexHome(account.Id,
                account.IsMain ? main : new CodexPaths(app.FolderFor(AgentKind.Codex, account.Id))))
            .ToList();
    }
}

public static class AntigravityHomes
{
    /// <summary>The main subscription's folder (~/.gemini) first, then one per other Antigravity subscription.</summary>
    public static IReadOnlyList<AntigravityHome> For(AccountsState accounts, AntigravityPaths main, AppPaths app)
    {
        return accounts.Of(AgentKind.Antigravity)
            .OrderByDescending(account => account.IsMain)
            .Select(account => new AntigravityHome(account.Id,
                account.IsMain ? main : new AntigravityPaths(app.FolderFor(AgentKind.Antigravity, account.Id))))
            .ToList();
    }
}

/// <summary>
///     Something a new subscription's folder can start with, copied from the agent's own folder: a file or
///     a folder at <paramref name="RelativePath" />, without the child named <paramref name="SkipChild" />.
/// </summary>
/// <param name="Key">Names the item for the texts and the form.</param>
public sealed record SeedItem(string Key, string RelativePath, bool IsFolder, string? SkipChild = null);

/// <summary>
///     Creates and deletes subscription folders. Only plain copies: Codex rewrites config.toml by replacing
///     the file, which would turn a link into a copy without a word, and the agents' SQLite state cannot be
///     shared at all. A file or folder the new folder already has stays (one kept from a removed
///     subscription keeps its own); an empty file counts as missing.
/// </summary>
public static class FolderSeed
{
    private const int MaxFiles = 5_000;
    private const long MaxBytes = 200L * 1024 * 1024;

    /// <summary>The items <paramref name="mainDir" /> has, in the order given.</summary>
    public static IReadOnlyList<SeedItem> Available(string mainDir, IEnumerable<SeedItem> items)
    {
        return items.Where(item => Exists(Path.Combine(mainDir, item.RelativePath), item.IsFolder)).ToList();
    }

    /// <summary>
    ///     Creates the folder and copies the chosen items; returns the items copied. Throws IOException when a copy fails
    ///     or is too large.
    /// </summary>
    public static IReadOnlyList<SeedItem> Create(string mainDir, string home, IEnumerable<SeedItem> all,
        IReadOnlyCollection<SeedItem> chosen)
    {
        Directory.CreateDirectory(home);
        var budget = new CopyBudget();
        var copied = new List<SeedItem>();
        foreach (var item in all.Where(chosen.Contains))
        {
            var source = Path.Combine(mainDir, item.RelativePath);
            var target = Path.Combine(home, item.RelativePath);
            if (!Exists(source, item.IsFolder) || Exists(target, item.IsFolder)) continue;

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            if (item.IsFolder)
            {
                CopyFolder(new DirectoryInfo(source), target, budget, item.SkipChild);
            }
            else
            {
                budget.Take(new FileInfo(source).Length);
                File.Copy(source, target, true);
            }

            copied.Add(item);
        }

        return copied;
    }

    /// <summary>
    ///     Deletes a subscription folder (login, sessions, history): only a direct child of <paramref name="parentDir" />;
    ///     a folder that is a link loses the link only. Nothing to delete is fine; a failure throws IOException.
    /// </summary>
    public static void Delete(string parentDir, string home)
    {
        var folder = new DirectoryInfo(home);
        var parent = Path.GetFullPath(parentDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!string.Equals(Path.GetDirectoryName(folder.FullName.TrimEnd(Path.DirectorySeparatorChar)), parent,
                StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Not a subscription folder of the app: {folder.FullName}", nameof(home));

        if (!folder.Exists) return;

        if (folder.LinkTarget is not null)
        {
            folder.Delete();
            return;
        }

        // .NET deletes links inside the tree without following them.
        folder.Delete(true);
    }

    private static bool Exists(string path, bool isFolder)
    {
        return isFolder ? Directory.Exists(path) : new FileInfo(path) is { Exists: true, Length: > 0 };
    }

    /// <summary>Copies files and subfolders; links are left out, so nothing outside the folder is copied.</summary>
    private static void CopyFolder(DirectoryInfo source, string target, CopyBudget budget, string? skip)
    {
        Directory.CreateDirectory(target);
        foreach (var entry in source.EnumerateFileSystemInfos())
        {
            if (entry.LinkTarget is not null || entry.Name == skip) continue;

            var destination = Path.Combine(target, entry.Name);
            if (entry is DirectoryInfo folder)
            {
                CopyFolder(folder, destination, budget, null);
            }
            else if (entry is FileInfo file)
            {
                budget.Take(file.Length);
                file.CopyTo(destination);
            }
        }
    }

    private sealed class CopyBudget
    {
        private long _bytes;
        private int _files;

        public void Take(long bytes)
        {
            _files++;
            _bytes += bytes;
            if (_files > MaxFiles || _bytes > MaxBytes)
                throw new IOException(
                    $"The main folder holds more than {MaxFiles} files or {MaxBytes / (1024 * 1024)} MB to copy.");
        }
    }
}

/// <summary>What a new Codex subscription's folder can start with, from the main Codex folder.</summary>
public static class CodexHomeSeed
{
    /// <summary>config.toml: model, MCP servers, trusted projects, sandbox and approval settings.</summary>
    public static readonly SeedItem Config = new("codex-config", "config.toml", false);

    /// <summary>AGENTS.md: the global instructions.</summary>
    public static readonly SeedItem Instructions = new("codex-instructions", "AGENTS.md", false);

    /// <summary>skills/ without .system, which Codex writes itself.</summary>
    public static readonly SeedItem Skills = new("codex-skills", "skills", true, ".system");

    public static readonly SeedItem Prompts = new("codex-prompts", "prompts", true);

    public static readonly SeedItem Rules = new("codex-rules", "rules", true);

    public static readonly IReadOnlyList<SeedItem> All = [Config, Instructions, Skills, Prompts, Rules];

    public static IReadOnlyList<SeedItem> Available(CodexPaths main)
    {
        return FolderSeed.Available(main.Home, All);
    }

    public static IReadOnlyList<SeedItem> Create(CodexPaths main, string home, IReadOnlyCollection<SeedItem> items)
    {
        return FolderSeed.Create(main.Home, home, All, items);
    }

    public static void Delete(AppPaths app, string accountId)
    {
        FolderSeed.Delete(app.CodexHomesDir, app.FolderFor(AgentKind.Codex, accountId));
    }
}

/// <summary>
///     What a new Antigravity subscription's folder can start with, from the main one (~/.gemini). Its
///     settings.json always gets the app's status-line command, so the card learns its state and limits.
/// </summary>
public static class AgyHomeSeed
{
    /// <summary>antigravity-cli/settings.json: trusted folders, model and other CLI settings.</summary>
    public static readonly SeedItem Settings = new("agy-settings", Path.Combine("antigravity-cli", "settings.json"),
        false);

    /// <summary>config/mcp_config.json: the MCP servers.</summary>
    public static readonly SeedItem McpServers = new("agy-mcp", Path.Combine("config", "mcp_config.json"), false);

    public static readonly IReadOnlyList<SeedItem> All = [Settings, McpServers];

    public static IReadOnlyList<SeedItem> Available(AntigravityPaths main)
    {
        return FolderSeed.Available(main.GeminiDir, All);
    }

    /// <param name="statusLineCommand">
    ///     The app's status-line command (<see cref="AgySettingsEditor.CommandFor" />) for the CLI beside the running app: a
    ///     status line of the app's own copied from the main folder is replaced by it (an older CLI would not record the
    ///     folder), one of the user's own stays.
    /// </param>
    public static IReadOnlyList<SeedItem> Create(AntigravityPaths main, string home,
        IReadOnlyCollection<SeedItem> items, string statusLineCommand)
    {
        var copied = FolderSeed.Create(main.GeminiDir, home, All, items);
        EnsureStatusLine(new AntigravityPaths(home).SettingsFile, statusLineCommand);
        return copied;
    }

    public static void Delete(AppPaths app, string accountId)
    {
        FolderSeed.Delete(app.AntigravityHomesDir, app.FolderFor(AgentKind.Antigravity, accountId));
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