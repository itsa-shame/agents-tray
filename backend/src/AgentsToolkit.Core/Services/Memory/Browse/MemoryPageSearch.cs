using System.Text;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>
///     The memory browser's search: every word of the query must be somewhere in the page (its title, text, project or
///     path), in any case and also inside a longer word. The store's own search finds whole words only and gives a
///     hundred pages at most, which is right for an agent and surprising in a window that filters as one types.
/// </summary>
public static class MemoryPageSearch
{
    /// <summary>How much of the text is shown before and after a match.</summary>
    private const int Before = 40;

    private const int After = 100;

    public static IReadOnlyList<string> Terms(string? query)
    {
        return (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static bool Matches(StorePage page, IReadOnlyList<string> terms)
    {
        return terms.All(term => Has(page.Title, term) || Has(page.Body, term) || Has(page.Place.Project, term) ||
                                 Has(page.Place.Path, term));
    }

    /// <summary>The text around the first word found in it, in one line; null when the text has none of them.</summary>
    public static string? Snippet(string body, IReadOnlyList<string> terms)
    {
        var at = terms.Select(term => body.IndexOf(term, StringComparison.OrdinalIgnoreCase)).Where(index => index >= 0)
            .DefaultIfEmpty(-1).Min();
        if (at < 0) return null;

        var start = Math.Max(0, at - Before);
        var end = Math.Min(body.Length, at + After);
        // Never half of a character that takes two places (an emoji).
        if (start > 0 && char.IsLowSurrogate(body[start])) start++;
        if (end < body.Length && char.IsLowSurrogate(body[end])) end--;
        return (start > 0 ? "…" : "") + OneLine(body[start..end]) + (end < body.Length ? "…" : "");
    }

    private static bool Has(string text, string term)
    {
        return text.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    private static string OneLine(string text)
    {
        var line = new StringBuilder(text.Length);
        foreach (var part in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0) line.Append(' ');
            line.Append(part);
        }

        return line.ToString();
    }
}
