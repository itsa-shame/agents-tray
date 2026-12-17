namespace AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

/// <summary>
///     The YAML frontmatter of a Markdown file (a skill's <c>SKILL.md</c>, a rule, a subagent), read as far as a
///     transfer needs it: the top-level keys, a key's value as a list of strings (a block list, a flow list
///     <c>[a, b]</c>, or one value with commas) or as one string (<see cref="Text" />). Nothing here is a YAML parser:
///     what it does not understand is a key with no values.
/// </summary>
/// <param name="Keys">The top-level keys, in the file's order.</param>
/// <param name="Body">The text after the frontmatter; the whole text without one.</param>
public sealed record Frontmatter(IReadOnlyList<string> Keys, string Body)
{
    private IReadOnlyDictionary<string, IReadOnlyList<string>> Lists { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>For each top-level key, its line and the lines under it, as written.</summary>
    private IReadOnlyDictionary<string, IReadOnlyList<string>> Raw { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    private const string Fence = "---";

    /// <summary>The values of a key; none when it is absent or has none.</summary>
    public IReadOnlyList<string> Values(string key)
    {
        return Lists.TryGetValue(key, out var values) ? values : [];
    }

    /// <summary>The first value of a key; null when it has none.</summary>
    public string? Value(string key)
    {
        return Values(key).FirstOrDefault();
    }

    /// <summary>
    ///     A key's value as one string, read as a YAML scalar (<see cref="YamlScalar" />): commas stay in it. Null when
    ///     the key is absent.
    /// </summary>
    public string? Text(string key)
    {
        return Raw.TryGetValue(key, out var lines) ? YamlScalar.Read(lines) : null;
    }

    /// <summary>A text has frontmatter only when its first line is the fence and a later one closes it.</summary>
    public static Frontmatter Parse(string text)
    {
        if (Split(text) is not { } split) return new Frontmatter([], text);

        var (front, body) = split;

        var keys = new List<string>();
        var lists = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        string? current = null;
        foreach (var line in front)
        {
            if (line.Length == 0 || line.TrimStart().StartsWith('#')) continue;

            if (KeyOf(line) is { } key)
            {
                current = key;
                keys.Add(current);
                lists[current] = Inline(line[(line.IndexOf(':') + 1)..]);
            }
            else if (current is not null && line.TrimStart().StartsWith("- ", StringComparison.Ordinal))
            {
                lists[current] = [.. lists[current], Unquoted(line.TrimStart()[2..])];
            }
        }

        var raw = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var span in Spans(front)) raw.TryAdd(span.Key, front[span.Start..span.End]);
        return new Frontmatter(keys, body) { Lists = lists, Raw = raw };
    }

    /// <summary>A fenced block of the fields, an empty line, then the body.</summary>
    public static string Compose(IEnumerable<FrontmatterField> fields, string body)
    {
        return Fenced(fields.SelectMany(LinesOf), body);
    }

    /// <summary>
    ///     <paramref name="text" /> with the fields' lines in place of the lines of the same keys (a key it lacks is added
    ///     at the end of its frontmatter) and <paramref name="body" /> after the frontmatter; every other key stays as
    ///     written. A field whose value is already the key's, and a body that says the same, keep their own lines, so a
    ///     text that already says all of it comes back unchanged. A text without frontmatter gets the fields alone.
    /// </summary>
    public static string Rewrite(string text, IReadOnlyList<FrontmatterField> fields, string body)
    {
        if (Split(text) is not { } split) return Compose(fields, body);

        var (front, oldBody) = split;

        var parsed = Parse(text);
        var changed = fields.Where(field => !Holds(parsed, field)).ToDictionary(field => field.Key, StringComparer.Ordinal);
        var sameBody = PortableText(oldBody) == PortableText(body);
        if (changed.Count == 0 && sameBody) return text;

        var lines = new List<string>();
        var index = 0;
        foreach (var span in Spans(front))
        {
            lines.AddRange(front[index..span.Start]);
            lines.AddRange(changed.Remove(span.Key, out var field) ? LinesOf(field) : front[span.Start..span.End]);
            index = span.End;
        }

        lines.AddRange(front[index..]);
        lines.AddRange(fields.Where(field => changed.ContainsKey(field.Key)).SelectMany(LinesOf));
        return Fenced(lines, sameBody ? oldBody : body);
    }

    /// <summary>The frontmatter's lines and the body; null when the text has no frontmatter.</summary>
    private static (List<string> Front, string Body)? Split(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        if (lines[0].TrimEnd() != Fence) return null;

        var end = Array.FindIndex(lines, 1, line => line.TrimEnd() == Fence);
        if (end < 0) return null;

        return (lines[1..end].ToList(), string.Join('\n', lines[(end + 1)..]).TrimStart('\n'));
    }

    private static string Fenced(IEnumerable<string> lines, string body)
    {
        return string.Join('\n', [Fence, .. lines, Fence, ""]) + "\n" + body.TrimStart('\n');
    }

    /// <summary>
    ///     Where each top-level key's lines are: its own line and the indented lines, list items and empty lines under
    ///     it, without the empty lines at their end.
    /// </summary>
    private static List<(string Key, int Start, int End)> Spans(IReadOnlyList<string> front)
    {
        var spans = new List<(string, int, int)>();
        for (var start = 0; start < front.Count; start++)
        {
            if (KeyOf(front[start]) is not { } key) continue;

            var end = start + 1;
            while (end < front.Count && (front[end].Trim().Length == 0 || char.IsWhiteSpace(front[end][0]) ||
                                         front[end][0] == '-'))
                end++;
            while (end > start + 1 && front[end - 1].Trim().Length == 0) end--;
            spans.Add((key, start, end));
            start = end - 1;
        }

        return spans;
    }

    /// <summary>The key a top-level line opens; null for any other line.</summary>
    private static string? KeyOf(string line)
    {
        var colon = line.IndexOf(':');
        return line.Length > 0 && !char.IsWhiteSpace(line[0]) && line[0] is not ('-' or '#') && colon > 0
            ? line[..colon].Trim()
            : null;
    }

    /// <summary>Whether the parsed frontmatter already gives the key the field's value.</summary>
    private static bool Holds(Frontmatter parsed, FrontmatterField field)
    {
        return field.AsList
            ? parsed.Raw.ContainsKey(field.Key) && parsed.Values(field.Key).SequenceEqual(field.Values, StringComparer.Ordinal)
            : parsed.Text(field.Key) == field.Values[0];
    }

    private static string PortableText(string text)
    {
        return text.Replace("\r\n", "\n").TrimEnd('\n', ' ', '\t');
    }

    private static IEnumerable<string> LinesOf(FrontmatterField field)
    {
        return field.AsList
            ? [$"{field.Key}:", .. field.Values.Select(value => $"  - {YamlScalar.Quoted(value)}")]
            : [$"{field.Key}: {YamlScalar.Plain(field.Values[0])}"];
    }

    private static IReadOnlyList<string> Inline(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0 || trimmed is "|" or ">" or "|-" or ">-") return [];

        if (trimmed.StartsWith('"') || trimmed.StartsWith('\''))
            return Unquoted(trimmed).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (trimmed.StartsWith('[') && trimmed.EndsWith(']')) trimmed = trimmed[1..^1];
        return trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Unquoted)
            .ToList();
    }

    private static string Unquoted(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length >= 2 && trimmed[0] == trimmed[^1] && trimmed[0] is '"' or '\'' ? trimmed[1..^1] : trimmed;
    }
}
