using System.Globalization;
using System.Text;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Codex;

/// <summary>
///     As much of TOML as an MCP server's tables in a Codex <c>config.toml</c> use: keys (bare, quoted, dotted), strings
///     (basic and literal, on one line), arrays over several lines, inline tables, and any other value kept as its text
///     (a number, a boolean). A string over several lines is refused: no server entry Codex documents has one. A value
///     is a <see cref="string" />, a list of values, a list of <see cref="Pair" /> (an inline table) or a
///     <see cref="Bare" />.
/// </summary>
internal sealed class TomlLite
{
    private bool AtEnd => _at >= _text.Length;

    private readonly string _text;
    private int _at;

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

    private string ReadString()
    {
        var quote = _text[_at];
        if (string.CompareOrdinal(_text, _at, new string(quote, 3), 0, 3) == 0)
            throw new FormatException("A string over several lines is not read.");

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
}
