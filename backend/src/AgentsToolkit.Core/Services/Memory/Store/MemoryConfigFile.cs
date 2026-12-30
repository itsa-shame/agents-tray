using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>
///     The store's configuration (<c>config.toml</c>, written by its <c>init</c>) brought to what the tray needs
///     (docs/shared-memory/PLAN.md, decisions 1, 10 and 11): a loopback port of the tray's choice, no embedding model, no
///     import of an agent's old sessions at a project's first session. Hooks and the MCP bridge are started by the
///     agents, not by the tray, and read this file, so the values live here and not in an environment. Only these
///     top-level keys are touched; every other line stays as the store wrote it.
/// </summary>
public static partial class MemoryConfigFile
{
    private const string Bind = "bind";

    /// <summary>The loopback port of the <c>bind</c> line; null without one that reads.</summary>
    public static int? Port(string text)
    {
        foreach (var line in TopLevel(Lines(text)))
            if (BindLine().Match(line) is { Success: true } match &&
                int.TryParse(match.Groups["port"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) &&
                port is > 0 and <= IPEndPoint.MaxPort)
                return port;

        return null;
    }

    /// <summary>The text with the tray's values set; unchanged when it has them already.</summary>
    public static string With(string text, int port)
    {
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = Lines(text).ToList();
        (string Key, string Value)[] wanted =
        [
            (Bind, $"\"127.0.0.1:{port.ToString(CultureInfo.InvariantCulture)}\""),
            ("embedding_provider", "\"none\""),
            ("backfill_on_start", "false")
        ];
        // After the bind line when the file has one, else at the top: a top-level key cannot follow a table's header.
        var insertAt = 0;
        foreach (var (key, value) in wanted)
        {
            var line = $"{key} = {value}";
            var top = TopLevel(lines).Count();
            var at = lines.FindIndex(0, top, existing => IsKey(existing, key));
            if (at >= 0)
            {
                lines[at] = line;
                insertAt = at + 1;
            }
            else
            {
                lines.Insert(insertAt, line);
                insertAt++;
            }
        }

        return string.Join(newline, lines);
    }

    private static string[] Lines(string text)
    {
        return text.Replace("\r\n", "\n").Split('\n');
    }

    /// <summary>The lines before the first table's header.</summary>
    private static IEnumerable<string> TopLevel(IEnumerable<string> lines)
    {
        return lines.TakeWhile(line => !line.TrimStart().StartsWith('['));
    }

    private static bool IsKey(string line, string key)
    {
        var trimmed = line.TrimStart();
        return trimmed.StartsWith(key, StringComparison.Ordinal) &&
               trimmed[key.Length..].TrimStart().StartsWith('=');
    }

    [GeneratedRegex("""^\s*bind\s*=\s*"127\.0\.0\.1:(?<port>\d{1,5})"\s*(#.*)?$""")]
    private static partial Regex BindLine();
}
