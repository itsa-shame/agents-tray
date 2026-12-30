namespace AgentsToolkit.Core.Services.Sessions.Processes;

/// <summary>
///     A process's environment as NUL-separated <c>NAME=value</c> entries (a Windows environment block,
///     /proc/&lt;pid&gt;/environ, the environment part of macOS's KERN_PROCARGS2), up to the first empty entry.
/// </summary>
public static class EnvironmentBlock
{
    /// <param name="ignoreCase">Windows names ignore case; Unix names do not.</param>
    /// <returns>The asked variables found, keyed by the asked spelling; the first entry of a name wins.</returns>
    public static IReadOnlyDictionary<string, string> Parse(string block, IReadOnlyCollection<string> names,
        bool ignoreCase)
    {
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in block.Split('\0'))
        {
            if (entry.Length == 0) break;

            // Windows keeps per-drive folders as "=C:=C:\x": no name before the first '='.
            var equals = entry.IndexOf('=', 1);
            if (entry[0] == '=' || equals < 0) continue;

            var name = names.FirstOrDefault(asked => string.Equals(asked, entry[..equals], comparison));
            if (name is not null && !found.ContainsKey(name)) found[name] = entry[(equals + 1)..];
        }

        return found;
    }
}