using System.Text.RegularExpressions;

namespace AgentsToolkit.WinUI.Common.Text;

/// <summary>
///     The part of Markdown that agents write in their notes, read into blocks to be shown: headings, paragraphs, lists
///     with check boxes, quotes, fenced code, tables, rules; bold, italic, code and links, the wiki's <c>[[page]]</c>
///     among them. Anything else, HTML included, stays the text it is: nothing of a page is lost or run.
/// </summary>
public static partial class Markdown
{
    /// <summary>How many spaces make a list item one deeper.</summary>
    private const int Indent = 2;

    private const int MaxDepth = 6;

    public static IReadOnlyList<MarkdownBlock> Parse(string text)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var blocks = new List<MarkdownBlock>();
        for (var at = 0; at < lines.Length;)
        {
            var line = lines[at];
            if (string.IsNullOrWhiteSpace(line))
                at++;
            else if (Fence().Match(line) is { Success: true } fence)
                blocks.Add(Fenced(lines, ref at, fence.Groups["mark"].Value));
            else if (IsTable(lines, at))
                blocks.Add(Table(lines, ref at));
            else if (Single(line) is { } block)
            {
                at++;
                // A list item or a quote goes on in the lines under it.
                blocks.Add(block.Kind is MarkdownBlockKind.ListItem or MarkdownBlockKind.Quote
                    ? block with { Inlines = Inlines(block.Text + Continued(lines, ref at)) }
                    : block);
            }
            else
            {
                at++;
                blocks.Add(new MarkdownBlock(MarkdownBlockKind.Paragraph, Inlines(line.Trim() + Continued(lines, ref at))));
            }
        }

        return blocks;
    }

    /// <summary>The line's stretches by their look.</summary>
    public static IReadOnlyList<MarkdownInline> Inlines(string text)
    {
        var inlines = new List<MarkdownInline>();
        Read(text, false, false, inlines);
        return inlines;
    }

    private static void Read(string text, bool bold, bool italic, List<MarkdownInline> into)
    {
        var from = 0;
        foreach (Match match in Look().Matches(text))
        {
            Plain(text[from..match.Index]);
            from = match.Index + match.Length;
            if (match.Groups["code"] is { Success: true } code)
                into.Add(new MarkdownInline(code.Value, bold, italic, true));
            else if (match.Groups["wiki"] is { Success: true } wiki)
                into.Add(new MarkdownInline(wiki.Value, bold, true));
            else if (match.Groups["url"] is { Success: true } url)
                into.Add(new MarkdownInline(match.Groups["label"].Value, bold, italic, Url: Safe(url.Value)));
            else if (match.Groups["bare"] is { Success: true } bare)
                into.Add(new MarkdownInline(bare.Value, bold, italic, Url: Safe(bare.Value)));
            else if (match.Groups["bold"] is { Success: true } strong)
                Read(strong.Value, true, italic, into);
            else if (match.Groups["italic"] is { Success: true } slanted)
                Read(slanted.Value, bold, true, into);
        }

        Plain(text[from..]);
        return;

        void Plain(string part)
        {
            if (part.Length > 0) into.Add(new MarkdownInline(part, bold, italic));
        }
    }

    /// <summary>The address when it is a web page's; a link to anything else is shown and leads nowhere.</summary>
    private static string? Safe(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" ? url : null;
    }

    /// <summary>A block a line starts by itself; null for a paragraph's line.</summary>
    private static MarkdownBlock? Single(string line)
    {
        if (Heading().Match(line) is { Success: true } heading)
            return new MarkdownBlock(MarkdownBlockKind.Heading, Inlines(heading.Groups["text"].Value),
                heading.Groups["marks"].Length);
        if (Line().IsMatch(line)) return new MarkdownBlock(MarkdownBlockKind.Rule, []);
        if (Quote().Match(line) is { Success: true } quote)
            return new MarkdownBlock(MarkdownBlockKind.Quote, [new MarkdownInline(quote.Groups["text"].Value)]);
        if (Item().Match(line) is not { Success: true } item) return null;

        var mark = item.Groups["mark"].Value;
        var marker = item.Groups["box"] is { Success: true } box ? box.Value == " " ? "☐" : "☑"
            : char.IsAsciiDigit(mark[0]) ? mark
            : "•";
        var depth = item.Groups["indent"].Value.Replace("\t", "  ").Length / Indent;
        return new MarkdownBlock(MarkdownBlockKind.ListItem, [new MarkdownInline(item.Groups["text"].Value)],
            Math.Min(depth, MaxDepth), marker);
    }

    /// <summary>The lines that belong to the block above: up to an empty one or one that starts a block.</summary>
    private static string Continued(string[] lines, ref int at)
    {
        var more = "";
        while (at < lines.Length && !string.IsNullOrWhiteSpace(lines[at]) && !Fence().IsMatch(lines[at]) &&
               !IsTable(lines, at) && Single(lines[at]) is null)
            more += " " + lines[at++].Trim();
        return more;
    }

    private static MarkdownBlock Fenced(string[] lines, ref int at, string mark)
    {
        var code = new List<string>();
        at++;
        // One that never closes holds the rest of the text.
        while (at < lines.Length && !lines[at].TrimStart().StartsWith(mark, StringComparison.Ordinal)) code.Add(lines[at++]);
        at++;
        return Code(code);
    }

    private static bool IsTable(string[] lines, int at)
    {
        return lines[at].Contains('|') && at + 1 < lines.Length && lines[at + 1].Contains('|') &&
               TableLine().IsMatch(lines[at + 1]);
    }

    /// <summary>A table as fixed-width lines with its columns lined up; the line under its header stays.</summary>
    private static MarkdownBlock Table(string[] lines, ref int at)
    {
        var rows = new List<string[]> { Cells(lines[at]) };
        at += 2;
        while (at < lines.Length && lines[at].Contains('|')) rows.Add(Cells(lines[at++]));

        var widths = Enumerable.Range(0, rows.Max(row => row.Length))
            .Select(column => rows.Max(row => column < row.Length ? row[column].Length : 0)).ToArray();
        var shown = rows.Select(row => string.Join("  ", row.Select((cell, column) => cell.PadRight(widths[column]))).TrimEnd())
            .ToList();
        shown.Insert(1, string.Join("  ", widths.Select(width => new string('─', Math.Max(1, width)))));
        return Code(shown);
    }

    private static string[] Cells(string line)
    {
        return line.Trim().Trim('|').Split('|').Select(cell => Plain(cell.Trim())).ToArray();
    }

    /// <summary>The words of a table's cell: bold and code have no look in the fixed-width lines.</summary>
    private static string Plain(string text)
    {
        return string.Concat(Inlines(text).Select(inline => inline.Text));
    }

    private static MarkdownBlock Code(IEnumerable<string> lines)
    {
        return new MarkdownBlock(MarkdownBlockKind.Code, [new MarkdownInline(string.Join('\n', lines), IsCode: true)]);
    }

    [GeneratedRegex(@"^\s*(?<mark>```|~~~)")]
    private static partial Regex Fence();

    [GeneratedRegex(@"^ {0,3}(?<marks>#{1,6})\s+(?<text>.*?)\s*#*\s*$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^ {0,3}(?:-(?:\s*-){2,}|\*(?:\s*\*){2,}|_(?:\s*_){2,})\s*$")]
    private static partial Regex Line();

    [GeneratedRegex(@"^\s*>\s?(?<text>.*)$")]
    private static partial Regex Quote();

    [GeneratedRegex(@"^(?<indent>[ \t]*)(?<mark>[-*+]|\d{1,4}[.)])\s+(?:\[(?<box>[ xX])\]\s+)?(?<text>.*)$")]
    private static partial Regex Item();

    [GeneratedRegex(@"^[\s|:-]*-[\s|:-]*$")]
    private static partial Regex TableLine();

    /// <summary>Code first, so nothing inside it is read; an underscore marks only at a word's edge (snake_case stays).</summary>
    [GeneratedRegex("""
                    `(?<code>[^`]+)`
                    |\[\[(?<wiki>[^\[\]]+)\]\]
                    |!?\[(?<label>[^\[\]]+)\]\((?<url>[^()\s]+)\)
                    |(?<bare>https?://[^\s<>()\[\]`*]+[^\s<>()\[\]`*.,;:!?])
                    |\*\*(?<bold>[^\s*](?:.*?[^\s])?)\*\*
                    |(?<!\w)__(?<bold>[^\s_](?:.*?[^\s])?)__(?!\w)
                    |(?<![\w*])\*(?<italic>[^\s*](?:[^*]*[^\s*])?)\*(?![\w*])
                    |(?<!\w)_(?<italic>[^\s_](?:[^_]*[^\s_])?)_(?!\w)
                    """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Look();
}
