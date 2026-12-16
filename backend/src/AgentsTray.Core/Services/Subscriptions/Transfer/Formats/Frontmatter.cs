namespace AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

/// <summary>
///     The YAML frontmatter of a Markdown file (a skill's <c>SKILL.md</c>, a rule), read as far as a transfer needs it:
///     the top-level keys, and a key's value as a list of strings (a block list, a flow list <c>[a, b]</c>, or one value
///     with commas). Nothing here is a YAML parser: what it does not understand is a key with no values.
/// </summary>
/// <param name="Keys">The top-level keys, in the file's order.</param>
/// <param name="Body">The text after the frontmatter; the whole text without one.</param>
public sealed record Frontmatter(IReadOnlyList<string> Keys, string Body)
{
    private IReadOnlyDictionary<string, IReadOnlyList<string>> Lists { get; init; } =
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

    /// <summary>A text has frontmatter only when its first line is the fence and a later one closes it.</summary>
    public static Frontmatter Parse(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        if (lines[0].TrimEnd() != Fence) return new Frontmatter([], text);

        var end = Array.FindIndex(lines, 1, line => line.TrimEnd() == Fence);
        if (end < 0) return new Frontmatter([], text);

        var keys = new List<string>();
        var lists = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        string? current = null;
        foreach (var line in lines[1..end])
        {
            if (line.Length == 0 || line.TrimStart().StartsWith('#')) continue;

            var colon = line.IndexOf(':');
            if (!char.IsWhiteSpace(line[0]) && line[0] != '-' && colon > 0)
            {
                current = line[..colon].Trim();
                keys.Add(current);
                lists[current] = Inline(line[(colon + 1)..]);
            }
            else if (current is not null && line.TrimStart().StartsWith("- ", StringComparison.Ordinal))
            {
                lists[current] = [.. lists[current], Unquoted(line.TrimStart()[2..])];
            }
        }

        var body = string.Join('\n', lines[(end + 1)..]).TrimStart('\n');
        return new Frontmatter(keys, body) { Lists = lists };
    }

    /// <summary>A fenced block of the fields, an empty line, then the body.</summary>
    public static string Compose(IEnumerable<FrontmatterField> fields, string body)
    {
        var lines = new List<string> { Fence };
        foreach (var field in fields)
            if (field.AsList)
            {
                lines.Add($"{field.Key}:");
                lines.AddRange(field.Values.Select(value => $"  - {Quoted(value)}"));
            }
            else
            {
                lines.Add($"{field.Key}: {Scalar(field.Values[0])}");
            }

        lines.Add(Fence);
        lines.Add("");
        return string.Join('\n', lines) + "\n" + body.TrimStart('\n');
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

    /// <summary>A plain word as it is; anything else in double quotes.</summary>
    private static string Scalar(string value)
    {
        return value.Length > 0 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-') ? value : Quoted(value);
    }

    private static string Quoted(string value)
    {
        return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
