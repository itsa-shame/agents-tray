namespace AgentsTray.SwiftGen;

/// <summary>
///     Writes the generated files under the repository's root: only the changed ones, and deletes the Swift files in the
///     generator's folders it no longer makes.
/// </summary>
public static class OutputFolder
{
    /// <summary>The number of files written or deleted.</summary>
    public static int Write(string root, IReadOnlyDictionary<string, string> files)
    {
        var changed = 0;
        foreach (var (relative, text) in files)
        {
            var path = Path.Combine(root, relative);
            if (Normalized(path) == text) continue;

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
            changed++;
        }

        foreach (var stale in Stale(root, files))
        {
            File.Delete(stale);
            changed++;
        }

        return changed;
    }

    /// <summary>The files that differ from what the generator writes (relative paths), missing ones included.</summary>
    public static IReadOnlyList<string> Differing(string root, IReadOnlyDictionary<string, string> files)
    {
        return files.Where(file => Normalized(Path.Combine(root, file.Key)) != file.Value).Select(file => file.Key)
            .ToList();
    }

    /// <summary>The Swift files in the generator's folders that it did not make (a model area that is gone).</summary>
    public static IReadOnlyList<string> Stale(string root, IReadOnlyDictionary<string, string> files)
    {
        var made = files.Keys.Select(relative => Path.GetFullPath(Path.Combine(root, relative)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Generator.Folders.Select(folder => Path.Combine(root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.swift", SearchOption.AllDirectories))
            .Where(path => !made.Contains(Path.GetFullPath(path)))
            .ToList();
    }

    /// <summary>A file's text with "\n" line ends (a checkout may have made them "\r\n"); null when it is missing.</summary>
    private static string? Normalized(string path)
    {
        return File.Exists(path) ? File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal) : null;
    }
}
