using System.Text.RegularExpressions;

namespace AgentsToolkit.Core.Services.Installations.Freeze;

/// <summary>
///     Codex's update check in a config.toml: the top-level <c>check_for_update_on_startup = false</c> (documented for
///     centrally managed updates). Edited line by line, so comments, order and the rest of the file stay as they were.
/// </summary>
public static partial class CodexUpdateConfig
{
    public const string Key = "check_for_update_on_startup";

    public static bool IsFrozen(string? toml)
    {
        return TopLevel(Lines(toml ?? "")).Any(line =>
            KeyLine().Match(line.Text) is { Success: true } match && match.Groups[1].Value == "false");
    }

    public static string With(string? toml, bool frozen)
    {
        var lines = Lines(toml ?? "");
        var existing = TopLevel(lines).Where(line => KeyLine().IsMatch(line.Text)).Select(line => line.Index)
            .ToHashSet();
        var newline = lines.Select(line => line.Ending).FirstOrDefault(ending => ending.Length > 0) ?? "\n";
        var kept = lines.Where(line => !existing.Contains(line.Index) || frozen).ToList();
        if (!frozen) return string.Concat(kept.Select(line => line.Text + line.Ending));

        var replaced = kept.Select(line => existing.Contains(line.Index) ? line with { Text = $"{Key} = false" } : line)
            .ToList();
        if (existing.Count > 0) return string.Concat(replaced.Select(line => line.Text + line.Ending));

        var firstTable = replaced.FindIndex(line => IsTableHeader(line.Text));
        var entry = new Line(-1, $"{Key} = false", newline);
        if (firstTable < 0 && replaced.Count > 0 && replaced[^1].Ending.Length == 0)
            replaced[^1] = replaced[^1] with { Ending = newline };

        replaced.Insert(firstTable < 0 ? replaced.Count : firstTable, entry);
        return string.Concat(replaced.Select(line => line.Text + line.Ending));
    }

    private static List<Line> Lines(string text)
    {
        var lines = new List<Line>();
        var start = 0;
        while (start < text.Length)
        {
            var end = text.IndexOf('\n', start);
            if (end < 0)
            {
                lines.Add(new Line(lines.Count, text[start..], ""));
                break;
            }

            var crlf = end > start && text[end - 1] == '\r';
            lines.Add(new Line(lines.Count, text[start..(crlf ? end - 1 : end)], crlf ? "\r\n" : "\n"));
            start = end + 1;
        }

        return lines;
    }

    private static IEnumerable<Line> TopLevel(IEnumerable<Line> lines)
    {
        return lines.TakeWhile(line => !IsTableHeader(line.Text));
    }

    private static bool IsTableHeader(string text)
    {
        return text.TrimStart().StartsWith('[');
    }

    [GeneratedRegex(@"^\s*check_for_update_on_startup\s*=\s*(true|false)\b")]
    private static partial Regex KeyLine();

    private sealed record Line(int Index, string Text, string Ending);
}