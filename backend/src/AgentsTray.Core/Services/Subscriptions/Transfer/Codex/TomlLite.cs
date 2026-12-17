using System.Globalization;
using System.Text;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Codex;

/// <summary>
///     As much of TOML as an MCP server's tables in a Codex <c>config.toml</c> and a custom agent's file use: keys
///     (bare, quoted, dotted), strings (basic and literal; over several lines only in a whole file), arrays over several
///     lines, inline tables, table headers, and any other value kept as its text (a number, a boolean, a date). A value is a
///     <see cref="string" />, a list of values, a list of <see cref="Pair" /> (an inline table) or a <see cref="Bare" />.
/// </summary>
internal sealed class TomlLite
{
    private bool AtEnd => _at >= _text.Length;

    private readonly string _text;
    private int _at;

    /// <summary>
    ///     Whether strings over several lines are read: in a whole file, not in a table's lines, which are cut from a
    ///     file line by line and would split such a string.
    /// </summary>
    private bool _multiline;

    private TomlLite(string text)
    {
        _text = text;
    }

    /// <summary>The keys and values of a table's lines (the lines after its header, up to the next header).</summary>
    /// <exception cref="FormatException">The lines are not the TOML this reads.</exception>
    public static IReadOnlyList<Pair> Table(string body)
    {
        var reader = new TomlLite(body);
        var pairs = new List<Pair>();
        while (true)
        {
            reader.Skip(true);
            if (reader.AtEnd) return pairs;

            pairs.Add(reader.ReadPair());
            reader.Skip(false);
            if (!reader.AtEnd && reader._text[reader._at] != '\n')
                throw reader.Error("a line's end");
        }
    }

    /// <summary>
    ///     A whole file: each key with its value, the table it is in and where its text is, and the tables' headers in the
    ///     file's order.
    /// </summary>
    /// <exception cref="FormatException">The text is not the TOML this reads.</exception>
    public static Document Read(string text)
    {
        var reader = new TomlLite(text) { _multiline = true };
        var entries = new List<Entry>();
        var tables = new List<IReadOnlyList<string>>();
        IReadOnlyList<string> table = [];
        while (true)
        {
            reader.Skip(true);
            if (reader.AtEnd) return new Document(entries, tables);

            if (reader._text[reader._at] == '[')
            {
                table = reader.ReadHeader();
                tables.Add(table);
            }
            else
            {
                var start = reader._at;
                var pair = reader.ReadPair();
                var end = reader._at;
                while (end > start && char.IsWhiteSpace(text[end - 1])) end--;
                entries.Add(new Entry(table, pair, start, end));
            }

            reader.Skip(false);
            if (!reader.AtEnd && reader._text[reader._at] != '\n')
                throw reader.Error("a line's end");
        }
    }

    /// <summary>The key path of a table's header line (<c>[a."b c".d]</c>); null when the line is no header.</summary>
    public static IReadOnlyList<string>? Header(string line)
    {
        var trimmed = line.TrimStart();
        if (!trimmed.StartsWith('[')) return null;

        var doubled = trimmed.StartsWith("[[", StringComparison.Ordinal);
        var reader = new TomlLite(trimmed) { _at = doubled ? 2 : 1 };
        try
        {
            reader.Skip(false);
            var path = reader.ReadKey();
            reader.Skip(false);
            return !reader.AtEnd && reader._text[reader._at] == ']' ? path : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>A string as TOML writes it: literal (single quotes, nothing escaped) where it can be, else basic.</summary>
    public static string Text(string value)
    {
        if (!value.Contains('\'') && !value.Any(char.IsControl)) return $"'{value}'";

        var text = new StringBuilder("\"");
        foreach (var c in value)
            text.Append(c switch
            {
                '\\' => @"\\",
                '"' => "\\\"",
                '\n' => @"\n",
                '\r' => @"\r",
                '\t' => @"\t",
                _ when char.IsControl(c) => string.Create(CultureInfo.InvariantCulture, $@"\u{(int)c:X4}"),
                _ => c.ToString()
            });

        return text.Append('"').ToString();
    }

    /// <summary>
    ///     A string over several lines as TOML writes it: literal (<c>'''</c>, nothing escaped) where it can be, else
    ///     basic (<c>"""</c>). The text starts on the line after the opening quotes.
    /// </summary>
    public static string MultilineText(string value)
    {
        if (!value.Contains("'''", StringComparison.Ordinal) && !value.Any(c => char.IsControl(c) && c is not ('\n' or '\t')))
            return "'''\n" + value + "'''";

        var text = new StringBuilder("\"\"\"\n");
        foreach (var c in value)
            text.Append(c switch
            {
                '\\' => @"\\",
                '"' => "\\\"",
                '\n' or '\t' => c.ToString(),
                '\r' => @"\r",
                _ when char.IsControl(c) => string.Create(CultureInfo.InvariantCulture, $@"\u{(int)c:X4}"),
                _ => c.ToString()
            });

        return text.Append("\"\"\"").ToString();
    }

    /// <summary>A key as TOML writes it: bare where it can be, else quoted.</summary>
    public static string Key(string key)
    {
        return key.Length > 0 && key.All(IsBareKey) ? key : Text(key);
    }

    private Pair ReadPair()
    {
        var path = ReadKey();
        Skip(false);
        if (AtEnd || _text[_at] != '=') throw Error("'='");

        _at++;
        Skip(false);
        return new Pair(path, ReadValue());
    }

    private List<string> ReadKey()
    {
        var path = new List<string>();
        while (true)
        {
            if (AtEnd) throw Error("a key");

            if (_text[_at] is '"' or '\'')
            {
                path.Add(ReadString());
            }
            else
            {
                var start = _at;
                while (!AtEnd && IsBareKey(_text[_at])) _at++;
                if (_at == start) throw Error("a key");

                path.Add(_text[start.._at]);
            }

            Skip(false);
            if (AtEnd || _text[_at] != '.') return path;

            _at++;
            Skip(false);
        }
    }

    private object ReadValue()
    {
        if (AtEnd) throw Error("a value");

        switch (_text[_at])
        {
            case '"' or '\'':
                return ReadString();
            case '[':
                return ReadArray();
            case '{':
                return ReadInlineTable();
            default:
                var start = _at;
                while (!AtEnd && _text[_at] is not (',' or ']' or '}' or '#' or '\n')) _at++;
                var text = _text[start.._at].Trim();
                return text.Length > 0 ? new Bare(text) : throw Error("a value");
        }
    }

    private List<object> ReadArray()
    {
        _at++;
        var values = new List<object>();
        while (true)
        {
            Skip(true);
            if (AtEnd) throw Error("']'");

            if (_text[_at] == ']')
            {
                _at++;
                return values;
            }

            values.Add(ReadValue());
            Skip(true);
            if (!AtEnd && _text[_at] == ',') _at++;
        }
    }

    private List<Pair> ReadInlineTable()
    {
        _at++;
        var pairs = new List<Pair>();
        while (true)
        {
            Skip(true);
            if (AtEnd) throw Error("'}'");

            if (_text[_at] == '}')
            {
                _at++;
                return pairs;
            }

            pairs.Add(ReadPair());
            Skip(true);
            if (!AtEnd && _text[_at] == ',') _at++;
        }
    }

    /// <summary>A header (<c>[a.b]</c>, or <c>[[a.b]]</c> for an array of tables) from its first bracket.</summary>
    private List<string> ReadHeader()
    {
        var close = string.CompareOrdinal(_text, _at, "[[", 0, 2) == 0 ? "]]" : "]";
        _at += close.Length;
        Skip(false);
        var path = ReadKey();
        Skip(false);
        if (string.CompareOrdinal(_text, _at, close, 0, close.Length) != 0) throw Error($"'{close}'");

        _at += close.Length;
        return path;
    }

    private string ReadString()
    {
        var quote = _text[_at];
        if (string.CompareOrdinal(_text, _at, new string(quote, 3), 0, 3) == 0)
            return _multiline ? ReadMultiline(quote) : throw new FormatException("A string over several lines is not read here.");

        _at++;
        var text = new StringBuilder();
        while (true)
        {
            if (AtEnd || _text[_at] == '\n') throw Error("the string's end");

            var c = _text[_at++];
            if (c == quote) return text.ToString();

            text.Append(c == '\\' && quote == '"' ? ReadEscape() : c.ToString());
        }
    }

    private string ReadEscape()
    {
        if (AtEnd) throw Error("an escape");

        var c = _text[_at++];
        switch (c)
        {
            case 'b': return "\b";
            case 't': return "\t";
            case 'n': return "\n";
            case 'f': return "\f";
            case 'r': return "\r";
            case 'e': return "\u001b";
            case '"': return "\"";
            case '\\': return "\\";
            case 'u' or 'U':
                var length = c == 'u' ? 4 : 8;
                if (_at + length > _text.Length ||
                    !int.TryParse(_text.AsSpan(_at, length), NumberStyles.HexNumber, CultureInfo.InvariantCulture,
                        out var code))
                    throw Error("a character's code");

                _at += length;
                return char.ConvertFromUtf32(code);
            default:
                throw Error("an escape");
        }
    }

    /// <summary>
    ///     A string over several lines from its opening quotes: a line end right after them is not part of it, a line end
    ///     is read as <c>\n</c>, and up to two quotes right before the closing ones belong to it. A basic one takes
    ///     escapes, and a backslash at a line's end takes away the line end and the spaces after it.
    /// </summary>
    private string ReadMultiline(char quote)
    {
        _at += 3;
        if (string.CompareOrdinal(_text, _at, "\r\n", 0, 2) == 0) _at += 2;
        else if (!AtEnd && _text[_at] == '\n') _at++;

        var closing = new string(quote, 3);
        var text = new StringBuilder();
        while (true)
        {
            if (AtEnd) throw Error("the string's end");

            if (string.CompareOrdinal(_text, _at, closing, 0, 3) == 0)
            {
                var extra = 0;
                while (extra < 2 && _at + 3 + extra < _text.Length && _text[_at + 3 + extra] == quote) extra++;
                _at += 3 + extra;
                return text.Append(quote, extra).ToString();
            }

            var c = _text[_at++];
            if (c == '\r' && !AtEnd && _text[_at] == '\n') continue;

            if (c != '\\' || quote != '"')
                text.Append(c);
            else if (!SkipEscapedLineEnd())
                text.Append(ReadEscape());
        }
    }

    /// <summary>After a backslash: when only spaces are left on its line, passes them, the line end and the spaces after.</summary>
    private bool SkipEscapedLineEnd()
    {
        var at = _at;
        while (at < _text.Length && _text[at] is ' ' or '\t' or '\r') at++;
        if (at >= _text.Length || _text[at] != '\n') return false;

        while (at < _text.Length && _text[at] is ' ' or '\t' or '\r' or '\n') at++;
        _at = at;
        return true;
    }

    /// <summary>Passes spaces, tabs, carriage returns and comments; line ends too when asked.</summary>
    private void Skip(bool lines)
    {
        while (!AtEnd)
        {
            var c = _text[_at];
            if (c == '#')
            {
                while (!AtEnd && _text[_at] != '\n') _at++;
            }
            else if (c is ' ' or '\t' or '\r' || (lines && c == '\n'))
            {
                _at++;
            }
            else
            {
                return;
            }
        }
    }

    private FormatException Error(string expected)
    {
        return new FormatException(string.Create(CultureInfo.InvariantCulture,
            $"Expected {expected} at character {_at + 1}."));
    }

    private static bool IsBareKey(char c)
    {
        return char.IsAsciiLetterOrDigit(c) || c is '_' or '-';
    }

    /// <summary>A key (its dotted path) with its value.</summary>
    public sealed record Pair(IReadOnlyList<string> Path, object Value);

    /// <summary>A value that is neither a string, an array nor an inline table, as its text.</summary>
    public sealed record Bare(string Text);

    /// <summary>A key of a file with its value, the header path of its table (none at the top) and its text's span.</summary>
    /// <param name="Start">Where the key starts.</param>
    /// <param name="End">Where its value ends, before any spaces and comment after it.</param>
    public sealed record Entry(IReadOnlyList<string> Table, Pair Pair, int Start, int End);

    /// <summary>A file read by <see cref="Read" />.</summary>
    public sealed record Document(IReadOnlyList<Entry> Entries, IReadOnlyList<IReadOnlyList<string>> Tables);
}
