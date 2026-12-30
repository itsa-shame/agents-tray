using System.Text;
using System.Text.RegularExpressions;

namespace AgentsToolkit.Sandbox.Services.Mutagen;

/// <summary>
///     Mutagen's ignore patterns as the stand-in applies them (Mutagen's own rules, in short): each pattern in order, the
///     last that matches decides; <c>!</c> un-ignores; a leading <c>/</c> anchors it at the root, a pattern with another
///     <c>/</c> matches the whole relative path, one without matches a name at any depth; a trailing <c>/</c> matches
///     folders only; <c>*</c>, <c>?</c>, <c>[…]</c> within a name, <c>**</c> across folders. <c>.git</c> is always ignored
///     (<c>--ignore-vcs</c>). An ignored folder's content is ignored with it.
/// </summary>
public sealed class IgnoreRules
{
    private readonly IReadOnlyList<(Regex Pattern, bool Negated, bool FoldersOnly, bool Path)> _rules;

    public IgnoreRules(IEnumerable<string> patterns)
    {
        _rules = patterns.Where(pattern => pattern.Trim().Length > 0).Select(Compile).ToList();
    }

    /// <summary>Whether a path (relative, <c>/</c>-separated) is ignored, its parents' rules first.</summary>
    public bool Ignores(string path, bool folder)
    {
        var parts = path.Split('/');
        for (var i = 1; i < parts.Length; i++)
            if (IgnoresOne(string.Join('/', parts.Take(i)), true))
                return true;

        return IgnoresOne(path, folder);
    }

    private bool IgnoresOne(string path, bool folder)
    {
        var name = path[(path.LastIndexOf('/') + 1)..];
        if (name == ".git") return true;

        var ignored = false;
        foreach (var (pattern, negated, foldersOnly, isPath) in _rules)
            if ((!foldersOnly || folder) && pattern.IsMatch(isPath ? path : name))
                ignored = !negated;
        return ignored;
    }

    private static (Regex, bool, bool, bool) Compile(string raw)
    {
        var pattern = raw.Trim();
        var negated = pattern.StartsWith('!');
        if (negated) pattern = pattern[1..];
        var foldersOnly = pattern.EndsWith('/');
        pattern = pattern.TrimEnd('/');
        var anchored = pattern.StartsWith('/');
        pattern = pattern.TrimStart('/');
        var isPath = anchored || pattern.Contains('/');
        return (new Regex("\\A" + Glob(pattern) + "\\z", RegexOptions.CultureInvariant), negated, foldersOnly, isPath);
    }

    private static string Glob(string pattern)
    {
        var regex = new StringBuilder();
        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            if (c == '*' && i + 1 < pattern.Length && pattern[i + 1] == '*')
            {
                var slash = i + 2 < pattern.Length && pattern[i + 2] == '/';
                regex.Append(slash ? "(?:.*/)?" : ".*");
                i += slash ? 2 : 1;
            }
            else
            {
                regex.Append(c switch
                {
                    '*' => "[^/]*",
                    '?' => "[^/]",
                    '[' when pattern.IndexOf(']', i) is var end and > 0 => Class(pattern[(i + 1)..end], ref i, end),
                    _ => Regex.Escape(c.ToString())
                });
            }
        }

        return regex.ToString();
    }

    private static string Class(string inside, ref int i, int end)
    {
        i = end;
        return "[" + (inside.StartsWith('!') ? "^" + inside[1..] : inside).Replace("\\", "\\\\", StringComparison.Ordinal) + "]";
    }
}
