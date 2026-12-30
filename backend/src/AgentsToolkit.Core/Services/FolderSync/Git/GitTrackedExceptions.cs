namespace AgentsToolkit.Core.Services.FolderSync.Git;

/// <summary>
///     The patterns that bring back the files git tracks although one of its rules matches them (a rule ignores only
///     untracked files; Mutagen's patterns hit every file, so django's tracked <c>tests/.coveragerc</c> under
///     <c>tests/.coverage*</c> was missing on the server, measured on a real machine in R6). Mutagen, like git, does not
///     look inside an ignored folder, so a folder on the way that is ignored is brought back with all it holds ignored
///     again (<c>!/bin/</c>, <c>/bin/*</c>), then the file (<c>!/bin/keep.txt</c>). They go after git's rules, so they win.
/// </summary>
public static class GitTrackedExceptions
{
    /// <summary>The folders on the way to the files, top down, each once (relative, <c>/</c> between parts).</summary>
    public static IReadOnlyList<string> Ancestors(IEnumerable<string> files)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
            for (var slash = file.IndexOf('/'); slash > 0; slash = file.IndexOf('/', slash + 1))
                if (seen.Add(file[..slash]))
                    result.Add(file[..slash]);

        return result;
    }

    /// <summary>The patterns for the tracked files a rule matches.</summary>
    /// <param name="files">The files (relative, <c>/</c> between parts).</param>
    /// <param name="ignoredFolders">Which of their <see cref="Ancestors" /> git's rules ignore.</param>
    public static IReadOnlyList<string> Patterns(IEnumerable<string> files, IReadOnlySet<string> ignoredFolders)
    {
        var patterns = new List<string>();
        var reopened = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files.Order(StringComparer.Ordinal))
        {
            var inside = false;
            for (var slash = file.IndexOf('/'); slash > 0; slash = file.IndexOf('/', slash + 1))
            {
                var folder = file[..slash];
                inside |= ignoredFolders.Contains(folder);
                if (!inside || !reopened.Add(folder)) continue;

                patterns.Add($"!/{Escape(folder)}/");
                patterns.Add($"/{Escape(folder)}/*");
            }

            patterns.Add($"!/{Escape(file)}");
        }

        return patterns;
    }

    /// <summary>A path as a literal pattern: the characters Mutagen's matcher reads as a pattern escaped.</summary>
    public static string Escape(string path)
    {
        var result = new System.Text.StringBuilder(path.Length);
        foreach (var character in path)
        {
            if (character is '\\' or '*' or '?' or '[' or ']' or '{' or '}') result.Append('\\');
            result.Append(character);
        }

        return result.ToString();
    }
}
