using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.Git;

/// <summary>
///     Git's ignore rules as Mutagen's patterns (decision 18 as S5 left it, docs/remote-agents/measurements/s4-s5-folders.md):
///     what git will ignore later too, not only what it ignores now. A rule of a <c>.gitignore</c> in a subfolder is
///     anchored there: one without a slash matches at any depth below it (<c>/sub/**/rule</c>), one with a slash from
///     there (<c>/sub/a/b</c>); a root's, <c>info/exclude</c>'s and the user's excludes file's as git reads them. Negations,
///     folders-only rules and <c>**</c> keep their meaning; braces, which git takes literally, are escaped. The rules keep
///     git's order (an excludes file first, then <c>info/exclude</c>, then the <c>.gitignore</c>s from the top down), so a
///     later one wins in both.
/// </summary>
public static class GitIgnoreRules
{
    /// <summary>The patterns of one rules file.</summary>
    /// <param name="baseDir">The folder the file applies to, relative to the mapping's, <c>/</c> between parts; "" for the top.</param>
    /// <param name="text">The file's text.</param>
    public static IEnumerable<string> Translate(string baseDir, string text)
    {
        var prefix = baseDir.Trim('/');
        foreach (var raw in text.Split('\n'))
        {
            if (Pattern(prefix, raw) is { } pattern) yield return pattern;
        }
    }

    /// <summary>One rule line as a pattern; null for a blank line, a comment, or what Mutagen could not read.</summary>
    public static string? Pattern(string prefix, string raw)
    {
        var line = TrimEnd(raw.TrimEnd('\r'));
        if (line.Length == 0 || line[0] == '#') return null;

        var negated = line[0] == '!';
        if (negated) line = line[1..];
        else if (line.StartsWith("\\!", StringComparison.Ordinal) || line.StartsWith("\\#", StringComparison.Ordinal))
            line = line[1..];

        var directoryOnly = line.EndsWith('/');
        line = line.TrimEnd('/');
        if (line.Length == 0) return null;

        var anchored = line.Contains('/');
        line = Escape(line.TrimStart('/'));
        if (line.Length == 0) return null;

        var body = prefix.Length == 0
            ? anchored ? "/" + line : line
            : anchored ? $"/{prefix}/{line}" : $"/{prefix}/**/{line}";
        var pattern = (negated ? "!" : "") + body + (directoryOnly ? "/" : "");
        return FolderIgnores.IsValid(pattern) ? pattern : null;
    }

    /// <summary>Trailing spaces go unless escaped (git's rule).</summary>
    private static string TrimEnd(string line)
    {
        var end = line.Length;
        while (end > 0 && line[end - 1] == ' ' && !(end > 1 && line[end - 2] == '\\')) end--;
        return line[..end];
    }

    /// <summary>Git reads braces literally; Mutagen's matcher takes them for alternatives.</summary>
    private static string Escape(string line)
    {
        return line.Replace("{", "\\{", StringComparison.Ordinal).Replace("}", "\\}", StringComparison.Ordinal);
    }
}
