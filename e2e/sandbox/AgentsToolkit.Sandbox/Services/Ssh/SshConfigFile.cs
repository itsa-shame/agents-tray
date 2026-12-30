using System.Text;

namespace AgentsToolkit.Sandbox.Services.Ssh;

/// <summary>
///     An ssh configuration file as OpenSSH reads it for one host: <c>Host</c> blocks whose patterns match the name given
///     (<c>*</c> and <c>?</c> globs, <c>!</c> negations), keywords before any block for every host, <c>Include</c> (one file,
///     <c>~</c> = the home), values possibly double-quoted, several for some keywords; the first value of a keyword wins,
///     the command line's before the file's. Enough for the tray's own file (one <c>Host agents-toolkit-&lt;id&gt;</c> each,
///     then an <c>Include</c> of the user's) and a user's <c>Host</c> entry with an <c>IdentityFile</c>.
/// </summary>
public static class SshConfigFile
{
    private const int MaxIncludes = 8;

    /// <summary>The keywords (lower case) and their values that apply to <paramref name="host" />.</summary>
    /// <param name="file">The file; null or <c>none</c> for no configuration.</param>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> For(string? file, string host, string home)
    {
        var found = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        if (file is null || file == "none") return found;

        Read(Expand(file, home), host, home, found, 0);
        return found;
    }

    /// <summary>A line's words: spaces separate them, double quotes keep spaces, <c>Key=Value</c> splits too.</summary>
    public static IReadOnlyList<string> Words(string line)
    {
        return Split(line, true);
    }

    /// <summary>
    ///     An option's value as words (<c>-o "UserKnownHostsFile=\"/a b/known_hosts\" /c"</c>): double quotes keep spaces,
    ///     an <c>=</c> is part of a word.
    /// </summary>
    public static IReadOnlyList<string> Values(string value)
    {
        return Split(value, false);
    }

    private static IReadOnlyList<string> Split(string line, bool keyword)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        var quoted = false;
        var any = false;
        foreach (var c in line.Trim())
        {
            if (c == '"')
            {
                quoted = !quoted;
                any = true;
                continue;
            }

            if (!quoted && (char.IsWhiteSpace(c) || (keyword && c == '=' && words.Count == 0)))
            {
                if (any) words.Add(word.ToString());
                word.Clear();
                any = false;
                continue;
            }

            word.Append(c);
            any = true;
        }

        if (any) words.Add(word.ToString());
        return words;
    }

    /// <summary>A file name as ssh expands it: <c>~</c> the home, <c>%%</c> a percent sign, forward slashes on Windows.</summary>
    public static string Expand(string value, string home)
    {
        var text = value.Replace("%%", "%", StringComparison.Ordinal);
        if (text == "~") return home;
        if (text.StartsWith("~/", StringComparison.Ordinal)) text = Path.Combine(home, text[2..]);
        return OperatingSystem.IsWindows() ? text.Replace('/', '\\') : text;
    }

    /// <summary>Whether a host name matches a <c>Host</c> line's patterns (any matches, no negation does).</summary>
    public static bool Matches(IReadOnlyList<string> patterns, string host)
    {
        var any = false;
        foreach (var pattern in patterns)
        {
            var negated = pattern.StartsWith('!');
            if (!Glob(negated ? pattern[1..] : pattern, host)) continue;
            if (negated) return false;
            any = true;
        }

        return any;
    }

    private static void Read(string file, string host, string home, Dictionary<string, IReadOnlyList<string>> found,
        int depth)
    {
        if (depth > MaxIncludes || !File.Exists(file)) return;

        var applies = true;
        foreach (var raw in File.ReadAllLines(file))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            var words = Words(line);
            if (words.Count < 1) continue;

            var keyword = words[0].ToLowerInvariant();
            var values = words.Skip(1).ToList();
            if (keyword == "host")
            {
                applies = Matches(values, host);
                continue;
            }

            if (keyword == "match")
            {
                applies = values is ["all"];
                continue;
            }

            if (!applies) continue;

            if (keyword == "include")
                foreach (var included in values)
                    Read(Expand(included, home), host, home, found, depth + 1);
            else if (keyword == "identityfile" && found.TryGetValue(keyword, out var earlier))
                found[keyword] = [.. earlier, .. values];
            else
                found.TryAdd(keyword, values);
        }
    }

    private static bool Glob(string pattern, string text)
    {
        if (pattern.Length == 0) return text.Length == 0;
        if (pattern[0] == '*')
        {
            for (var i = 0; i <= text.Length; i++)
                if (Glob(pattern[1..], text[i..]))
                    return true;
            return false;
        }

        return text.Length > 0 && (pattern[0] == '?' || char.ToLowerInvariant(pattern[0]) == char.ToLowerInvariant(text[0])) &&
               Glob(pattern[1..], text[1..]);
    }
}
