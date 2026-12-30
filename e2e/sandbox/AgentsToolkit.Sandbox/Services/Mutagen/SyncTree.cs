using System.Security.Cryptography;
using AgentsToolkit.Sandbox.Services.Mutagen.Models;

namespace AgentsToolkit.Sandbox.Services.Mutagen;

/// <summary>
///     One side of a session on disk: scanned into paths (relative, <c>/</c>-separated) and entries — folders, files with
///     a SHA-1 of their content and their executable bit — the ignored paths left out; and changed: a file copied from the
///     other side (its executable bit too, where the OS keeps one), a path removed.
/// </summary>
public sealed class SyncTree(string root, IgnoreRules ignores)
{
    public string Root { get; } = root;

    public IReadOnlyDictionary<string, SyncEntry> Scan()
    {
        var entries = new Dictionary<string, SyncEntry>(StringComparer.Ordinal);
        if (Directory.Exists(Root)) Walk(Root, "", entries);
        return entries;
    }

    public string PathOf(string relative)
    {
        return Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>The other side's entry made here: a folder made, a file copied over what is there.</summary>
    public void Take(SyncTree from, string relative, SyncEntry entry)
    {
        var target = PathOf(relative);
        if (entry.Kind == SyncEntry.Directory)
        {
            if (File.Exists(target)) File.Delete(target);
            Directory.CreateDirectory(target);
            return;
        }

        if (Directory.Exists(target)) Directory.Delete(target, true);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var staged = target + ".mutagen-stage";
        File.Copy(from.PathOf(relative), staged, true);
        if (!OperatingSystem.IsWindows())
        {
            var mode = File.GetUnixFileMode(staged);
            File.SetUnixFileMode(staged, entry.Executable ? mode | UnixFileMode.UserExecute : mode & ~UnixFileMode.UserExecute);
        }

        File.Move(staged, target, true);
    }

    public void Remove(string relative)
    {
        var target = PathOf(relative);
        if (Directory.Exists(target)) Directory.Delete(target, true);
        else if (File.Exists(target)) File.Delete(target);
    }

    private void Walk(string folder, string prefix, Dictionary<string, SyncEntry> entries)
    {
        foreach (var path in Directory.EnumerateFileSystemEntries(folder).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(path);
            if (name.EndsWith(".mutagen-stage", StringComparison.Ordinal)) continue;

            var relative = prefix.Length == 0 ? name : prefix + "/" + name;
            var isFolder = Directory.Exists(path);
            if (ignores.Ignores(relative, isFolder)) continue;

            if (isFolder)
            {
                entries[relative] = new SyncEntry(SyncEntry.Directory, null, false);
                Walk(path, relative, entries);
                continue;
            }

            try
            {
                entries[relative] = new SyncEntry(SyncEntry.File, Digest(path), Executable(path));
            }
            catch (IOException)
            {
                // Being written: the next cycle sees it.
            }
        }
    }

    private static string Digest(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexStringLower(SHA1.HashData(stream));
    }

    private static bool Executable(string file)
    {
        return !OperatingSystem.IsWindows() && (File.GetUnixFileMode(file) & UnixFileMode.UserExecute) != 0;
    }
}
