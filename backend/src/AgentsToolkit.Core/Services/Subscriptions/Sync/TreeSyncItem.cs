using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.Subscriptions.Sync;

/// <summary>
///     A folder copied file by file (skills/, rules/), without its child named <see cref="SeedItem.SkipChild" /> and the
///     children <paramref name="skipsChild" /> names, on either side: what is skipped is never compared, copied or
///     removed. A file removed leaves no empty folder behind.
/// </summary>
/// <param name="skipsChild">Further children of the item's folder to leave alone (a skill synced from claude.ai, the tray's own).</param>
public sealed class TreeSyncItem(SeedItem seed, Func<FileSystemInfo, bool>? skipsChild = null) : SyncItem(seed)
{
    public override IReadOnlyList<string> Entries(string home)
    {
        var root = new DirectoryInfo(RootIn(home));
        if (!root.Exists || root.LinkTarget is not null) return [];

        var entries = new List<string>();
        foreach (var child in root.EnumerateFileSystemInfos().Where(child => !Skips(child)))
            Collect(child, child.Name, entries);

        entries.Sort(StringComparer.Ordinal);
        return entries;
    }

    public override byte[] Read(string home, string entry)
    {
        return File.ReadAllBytes(PathIn(home, entry));
    }

    public override void Write(string home, string entry, byte[] contents)
    {
        SharedFile.WriteAllBytesAtomic(PathIn(home, entry), contents);
    }

    public override void Delete(string home, string entry)
    {
        var file = PathIn(home, entry);
        File.Delete(file);
        var root = Path.GetFullPath(RootIn(home));
        for (var folder = Path.GetDirectoryName(file);
             folder is not null && folder.Length > root.Length && !Directory.EnumerateFileSystemEntries(folder).Any();
             folder = Path.GetDirectoryName(folder))
            Directory.Delete(folder);
    }

    private bool Skips(FileSystemInfo child)
    {
        return child.Name == Seed.SkipChild || (skipsChild?.Invoke(child) ?? false);
    }

    private static void Collect(FileSystemInfo entry, string relative, List<string> entries)
    {
        if (entry.LinkTarget is not null) return;

        switch (entry)
        {
            case FileInfo:
                entries.Add(relative);
                break;
            case DirectoryInfo folder:
                foreach (var child in folder.EnumerateFileSystemInfos())
                    Collect(child, $"{relative}/{child.Name}", entries);

                break;
        }
    }

    private string RootIn(string home)
    {
        return Path.Combine(home, Seed.RelativePath);
    }

    private string PathIn(string home, string entry)
    {
        return Path.Combine(RootIn(home), entry.Replace('/', Path.DirectorySeparatorChar));
    }
}
