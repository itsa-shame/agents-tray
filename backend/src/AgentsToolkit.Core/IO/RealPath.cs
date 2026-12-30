using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.IO;

/// <summary>
///     A path with every link on its way resolved — symbolic links, and junctions on Windows — the way git and the OS
///     report a folder's location (macOS's <c>/tmp</c> and <c>/var/folders</c> are links into <c>/private</c>; a
///     user's projects folder may be a link). Two spellings of one folder compare equal by their real paths; the folder
///     the user gave stays what the tray stores and shows. A <c>subst</c> drive on Windows is not resolved: git reports
///     it as given.
/// </summary>
public static class RealPath
{
    /// <summary>A chain of links longer than this is taken as a loop, and the path is left as it is from there.</summary>
    private const int MaxLinks = 40;

    private static readonly char[] Separators = ['\\', '/'];

    /// <summary>The full path with its links resolved, without a separator at its end; what does not exist stays as written.</summary>
    public static string Of(string path)
    {
        var links = 0;
        return Resolve(Path.GetFullPath(path), ref links);
    }

    /// <summary>Whether two paths name the same folder or file: by their real paths, case ignored where the OS's file system ignores it.</summary>
    public static bool Same(string a, string b, HostOs os)
    {
        var comparison = os == HostOs.Linux ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return string.Equals(Trimmed(Path.GetFullPath(a)), Trimmed(Path.GetFullPath(b)), comparison) ||
               string.Equals(Of(a), Of(b), comparison);
    }

    private static string Resolve(string full, ref int links)
    {
        var root = Path.GetPathRoot(full) ?? "";
        var current = root;
        var parts = full[root.Length..].Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < parts.Length; i++)
        {
            current = Path.Combine(current, parts[i]);
            if (LinkOf(current) is not { } target) continue;
            if (++links > MaxLinks) return Trimmed(Path.Combine([current, .. parts[(i + 1)..]]));

            // A target is relative to the link's folder, and may hold links of its own.
            var resolved = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(current) ?? root, target));
            current = Resolve(resolved, ref links);
        }

        return Trimmed(current);
    }

    /// <summary>The link's target as written; null for a path that is no link (or cannot be read).</summary>
    private static string? LinkOf(string path)
    {
        try
        {
            FileSystemInfo info = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
            return info.Exists ? info.LinkTarget : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string Trimmed(string path)
    {
        var trimmed = Path.TrimEndingDirectorySeparator(path);
        return trimmed.Length == 0 ? path : trimmed;
    }
}
