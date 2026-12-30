namespace AgentsToolkit.Backend.Ide;

/// <summary>
///     A folder with its links resolved, part by part, so a launch and a helper name one folder alike: macOS's
///     <c>/var</c> and <c>/tmp</c> lead to <c>/private/…</c>, and Neovim reports its working folder resolved while the
///     tray names the folder as it was picked. A folder that does not exist or cannot be read stays as given.
/// </summary>
internal static class FolderLinks
{
    private const int MaxLinks = 40;

    public static string Resolve(string folder)
    {
        try
        {
            if (!Path.IsPathFullyQualified(folder) || !Directory.Exists(folder)) return folder;

            var links = 0;
            return Walk(Path.GetFullPath(folder), ref links);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return folder;
        }
    }

    private static string Walk(string full, ref int links)
    {
        var root = Path.GetPathRoot(full) ?? "";
        var current = root;
        var parts = full[root.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var next = Path.Combine(current, part);
            var target = new DirectoryInfo(next).LinkTarget;
            if (target is null)
            {
                current = next;
                continue;
            }

            if (++links > MaxLinks) throw new IOException($"More than {MaxLinks} links in {full}");

            // A relative target is relative to the link's own folder, which is `current`.
            current = Walk(Path.GetFullPath(target, current), ref links);
        }

        return current;
    }
}
