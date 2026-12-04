using AgentsTray.Core.Paths;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Subscriptions.Folders;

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
    ///     Deletes the folder of the agent's subscription <paramref name="accountId" />; the main subscription's (the
    ///     agent's own) is never one (<see cref="ArgumentException" />).
    /// </summary>
    public static void DeleteFolderOf(AppPaths app, AgentKind agent, string accountId)
    {
        Delete(app.HomesDirOf(agent), app.FolderFor(agent, accountId));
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