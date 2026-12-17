using System.Globalization;
using System.Text;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

/// <summary>
///     One YAML scalar of a frontmatter key, read the way YAML reads it: plain (the rest of the line with the indented
///     lines under it folded in), in double quotes with escapes, in single quotes, or a block (<c>|</c> keeps the lines,
///     <c>&gt;</c> folds them, <c>-</c> and <c>+</c> choose the line ends at its end). Lenient where the agents are: a
///     plain value keeps a <c>#</c> and a <c>: </c> as text, and a quote that is never closed ends with the text.
/// </summary>
internal static class YamlScalar
{
    /// <summary>The value of a key from its line and the lines under it.</summary>
    public static string Read(IReadOnlyList<string> lines)
    {
        var first = lines[0];
        var value = first[(first.IndexOf(':') + 1)..].Trim();
        var rest = lines.Skip(1).ToList();
        if (value.StartsWith('|') || value.StartsWith('>')) return Block(value, rest);

        if (value.StartsWith('"') || value.StartsWith('\''))
            return Quoted(string.Join('\n', [value, .. rest]), value[0]);

        return Fold([value, .. rest.Select(line => line.Trim())]);
    }

    /// <summary>A plain word as it is; anything else in double quotes.</summary>
    public static string Plain(string value)
    {
        return value.Length > 0 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-') ? value : Quoted(value);
    }

    /// <summary>A value in double quotes, with what cannot stand there escaped.</summary>
    public static string Quoted(string value)
    {
        var text = new StringBuilder("\"");
        foreach (var c in value)
            text.Append(c switch
            {
                '\\' => @"\\",
                '"' => "\\\"",
                '\n' => @"\n",
                '\r' => @"\r",
                '\t' => @"\t",
                _ when char.IsControl(c) => string.Create(CultureInfo.InvariantCulture, $@"\x{(int)c:X2}"),
                _ => c.ToString()
            });

        return text.Append('"').ToString();
    }

    /// <summary>Lines joined by a space; an empty line between two is a line end.</summary>
    private static string Fold(IEnumerable<string> lines)
    {
        var text = new StringBuilder();
        var breaks = 0;
        foreach (var line in lines)
        {
            if (line.Length == 0)
            {
                if (text.Length > 0) breaks++;
                continue;
            }

            if (text.Length > 0) text.Append(breaks == 0 ? " " : new string('\n', breaks));
            text.Append(line);
            breaks = 0;
        }

        return text.ToString();
    }

    /// <summary>A quoted scalar from its opening quote: escapes in double quotes, <c>''</c> in single ones; line ends fold.</summary>
    private static string Quoted(string text, char quote)
    {
        var value = new StringBuilder();
        for (var at = 1; at < text.Length; at++)
        {
            var c = text[at];
            if (c == quote)
            {
                if (quote == '\'' && at + 1 < text.Length && text[at + 1] == '\'')
                {
                    value.Append('\'');
                    at++;
                    continue;
                }

                return value.ToString();
            }

            if (c == '\n')
            {
                at = FoldBreak(text, at, value) - 1;
            }
            else if (c == '\\' && quote == '"' && at + 1 < text.Length)
            {
                at = Escape(text, at + 1, value);
            }
            else
            {
                value.Append(c);
            }
        }

        return value.ToString();
    }

    /// <summary>
    ///     A line end inside quotes: the spaces around it go; one line end is a space, several are one line end fewer.
    /// </summary>
    /// <returns>Where the text goes on.</returns>
    private static int FoldBreak(string text, int at, StringBuilder value)
    {
        while (value.Length > 0 && value[^1] is ' ' or '\t') value.Length--;

        var breaks = 0;
        while (at < text.Length && text[at] is '\n' or ' ' or '\t')
        {
            if (text[at] == '\n') breaks++;
            at++;
        }

        value.Append(breaks == 1 ? " " : new string('\n', breaks - 1));
        return at;
    }

    /// <summary>The escape that starts at <paramref name="at" /> (after its backslash).</summary>
    /// <returns>The index of its last character.</returns>
    private static int Escape(string text, int at, StringBuilder value)
    {
        var c = text[at];
        switch (c)
        {
            case '\n':
                // An escaped line end joins the lines without a space.
                while (at + 1 < text.Length && text[at + 1] is ' ' or '\t') at++;
                return at;
            case 'x' or 'u' or 'U':
                var length = c switch { 'x' => 2, 'u' => 4, _ => 8 };
                if (at + length < text.Length &&
                    int.TryParse(text.AsSpan(at + 1, length), NumberStyles.HexNumber, CultureInfo.InvariantCulture,
                        out var code) && code is >= 0 and <= 0x10FFFF and not (>= 0xD800 and <= 0xDFFF))
                {
                    value.Append(char.ConvertFromUtf32(code));
                    return at + length;
                }

                value.Append('\\').Append(c);
                return at;
            default:
                value.Append(c switch
                {
                    '0' => "\0",
                    'a' => "\a",
                    'b' => "\b",
                    't' or '\t' => "\t",
                    'n' => "\n",
                    'v' => "\v",
                    'f' => "\f",
                    'r' => "\r",
                    'e' => ((char)0x1B).ToString(),
                    'N' => ((char)0x85).ToString(),
                    '_' => ((char)0xA0).ToString(),
                    'L' => ((char)0x2028).ToString(),
                    'P' => ((char)0x2029).ToString(),
                    ' ' or '"' or '/' or '\\' => c.ToString(),
                    _ => "\\" + c
                });
                return at;
        }
    }

    /// <summary>A block scalar: its header (<c>|</c> or <c>&gt;</c>, then <c>-</c>, <c>+</c> or an indent) and its lines.</summary>
    private static string Block(string header, IReadOnlyList<string> lines)
    {
        var folded = header[0] == '>';
        var chomp = header.Contains('-') ? '-' : header.Contains('+') ? '+' : ' ';
        var digit = header.FirstOrDefault(char.IsAsciiDigit);
        var indent = digit != default
            ? digit - '0'
            : lines.FirstOrDefault(line => line.Trim().Length > 0) is { } first
                ? first.Length - first.TrimStart(' ').Length
                : 0;

        var content = lines.Select(line => line.Trim().Length == 0 ? "" : line[Math.Min(indent, Indent(line))..]).ToList();
        var trailing = 0;
        while (content.Count > 0 && content[^1].Length == 0)
        {
            content.RemoveAt(content.Count - 1);
            trailing++;
        }

        if (content.Count == 0) return "";

        var text = folded ? FoldBlock(content) : string.Join('\n', content);
        return chomp switch
        {
            '-' => text,
            '+' => text + new string('\n', trailing + 1),
            _ => text + "\n"
        };
    }

    /// <summary>
    ///     A folded block: lines of the block's own indent are joined by a space; an empty line is a line end, and a
    ///     more indented line keeps its own line.
    /// </summary>
    private static string FoldBlock(IReadOnlyList<string> content)
    {
        var text = new StringBuilder();
        var breaks = 0;
        var previousIndented = true;
        foreach (var line in content)
        {
            if (line.Length == 0)
            {
                breaks++;
                continue;
            }

            var indented = char.IsWhiteSpace(line[0]);
            if (text.Length == 0)
                text.Append(new string('\n', breaks));
            else if (!indented && !previousIndented)
                text.Append(breaks == 0 ? " " : new string('\n', breaks));
            else
                text.Append('\n').Append(new string('\n', breaks));

            text.Append(line);
            previousIndented = indented;
            breaks = 0;
        }

        return text.ToString();
    }

    private static int Indent(string line)
    {
        return line.Length - line.TrimStart(' ').Length;
    }
}
