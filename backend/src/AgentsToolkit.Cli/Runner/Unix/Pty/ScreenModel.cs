using System.Text;

namespace AgentsToolkit.Cli.Runner.Unix.Pty;

/// <summary>
///     What a terminal shows of an agent's output, as far as finding a prompt on it needs: the characters and where they
///     stand. An agent draws only the cells that change, so its output alone does not hold the text. Colours, modes and
///     titles are skipped; the alternate screen is kept as the one screen, cleared when it is entered or left.
/// </summary>
/// <remarks>Not thread safe: its owner locks.</remarks>
internal sealed class ScreenModel
{
    private const int TabWidth = 8;

    private readonly Decoder _decoder = new UTF8Encoding(false).GetDecoder();
    private readonly StringBuilder _sequence = new();
    private char[][] _rows;
    private int _width;
    private int _column;
    private int _row;
    private int _savedColumn;
    private int _savedRow;
    private int _top;
    private int _bottom;
    private State _state;

    public ScreenModel(int columns, int rows)
    {
        _width = Math.Max(1, columns);
        _rows = Blank(Math.Max(1, rows));
        _bottom = _rows.Length - 1;
    }

    public string Text => string.Join('\n', _rows.Select(row => new string(row).TrimEnd()));

    /// <summary>A new size: what fits stays, and the agent draws the rest again.</summary>
    public void Resize(int columns, int rows)
    {
        var old = _rows;
        _width = Math.Max(1, columns);
        _rows = Blank(Math.Max(1, rows));
        for (var y = 0; y < Math.Min(old.Length, _rows.Length); y++)
            Array.Copy(old[y], _rows[y], Math.Min(old[y].Length, _width));
        (_top, _bottom) = (0, _rows.Length - 1);
        MoveTo(_row, _column);
    }

    public void Feed(ReadOnlySpan<byte> output)
    {
        var characters = new char[_decoder.GetCharCount(output, false)];
        _decoder.GetChars(output, characters, false);
        foreach (var c in characters) Take(c);
    }

    private void Take(char c)
    {
        switch (_state)
        {
            case State.Text:
                TakeText(c);
                break;
            case State.Escape:
                TakeEscape(c);
                break;
            case State.Control:
                if (c is >= '@' and <= '~')
                {
                    _state = State.Text;
                    Run(c, _sequence.ToString());
                }
                else
                {
                    _sequence.Append(c);
                }

                break;
            case State.String:
                // An OSC, DCS or APC string ends with BEL or ESC \.
                if (c == '\a') _state = State.Text;
                else if (c == '\u001b') _state = State.StringEscape;
                break;
            case State.StringEscape:
                _state = c == '\\' ? State.Text : State.String;
                break;
            case State.Charset:
                _state = State.Text;
                break;
        }
    }

    private void TakeText(char c)
    {
        switch (c)
        {
            case '\u001b':
                _state = State.Escape;
                break;
            case '\r':
                _column = 0;
                break;
            case '\n':
                LineFeed();
                break;
            case '\b':
                _column = Math.Max(0, Math.Min(_column, _width - 1) - 1);
                break;
            case '\t':
                _column = Math.Min(_width - 1, (_column / TabWidth + 1) * TabWidth);
                break;
            default:
                // The second half of a pair and what combines with the character before take no cell.
                if (!char.IsControl(c) && !char.IsLowSurrogate(c) &&
                    char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    Put(c);
                break;
        }
    }

    private void TakeEscape(char c)
    {
        _state = State.Text;
        switch (c)
        {
            case '[':
                _sequence.Clear();
                _state = State.Control;
                break;
            case ']' or 'P' or '_' or '^' or 'X':
                _state = State.String;
                break;
            case '(' or ')' or '*' or '+' or '#' or '%':
                _state = State.Charset;
                break;
            case '7':
                (_savedRow, _savedColumn) = (_row, _column);
                break;
            case '8':
                MoveTo(_savedRow, _savedColumn);
                break;
            case 'M':
                if (_row == _top) Scroll(-1);
                else MoveTo(_row - 1, _column);
                break;
            case 'D':
                LineFeed();
                break;
            case 'E':
                _column = 0;
                LineFeed();
                break;
            case 'c':
                Clear(0, _rows.Length - 1);
                MoveTo(0, 0);
                break;
        }
    }

    private void Put(char c)
    {
        var cells = IsWide(c) ? 2 : 1;
        if (_column + cells > _width)
        {
            _column = 0;
            LineFeed();
        }

        _rows[_row][_column] = c;
        if (cells == 2 && _column + 1 < _width) _rows[_row][_column + 1] = ' ';
        _column += cells;
    }

    private void Run(char final, string sequence)
    {
        var isPrivate = sequence.StartsWith('?');
        // "<", "=", ">" and intermediate characters: keyboard protocols, cursor shapes, queries.
        if (!isPrivate && sequence.Any(c => c is not (>= '0' and <= '9' or ';' or ':'))) return;

        var numbers = (isPrivate ? sequence[1..] : sequence).Split(';')
            .Select(part => int.TryParse(part, out var number) ? number : 0).ToArray();
        var first = numbers[0];
        var count = Math.Max(1, first);
        if (isPrivate)
        {
            if (final is 'h' or 'l' && numbers.Any(mode => mode is 47 or 1047 or 1049)) Clear(0, _rows.Length - 1);
            return;
        }

        switch (final)
        {
            case 'A': MoveTo(_row - count, _column); break;
            case 'B' or 'e': MoveTo(_row + count, _column); break;
            case 'C' or 'a': MoveTo(_row, _column + count); break;
            case 'D': MoveTo(_row, Math.Min(_column, _width - 1) - count); break;
            case 'E': MoveTo(_row + count, 0); break;
            case 'F': MoveTo(_row - count, 0); break;
            case 'G' or '`': MoveTo(_row, count - 1); break;
            case 'd': MoveTo(count - 1, _column); break;
            case 'H' or 'f': MoveTo(count - 1, Math.Max(1, numbers.ElementAtOrDefault(1)) - 1); break;
            case 'J': EraseScreen(first); break;
            case 'K': EraseRow(first); break;
            case 'X': Fill(_row, _column, _column + count); break;
            case '@': ShiftCells(count); break;
            case 'P': ShiftCells(-count); break;
            case 'L': ShiftRows(_row, -count); break;
            case 'M': ShiftRows(_row, count); break;
            case 'S': Scroll(count); break;
            case 'T': Scroll(-count); break;
            case 's': (_savedRow, _savedColumn) = (_row, _column); break;
            case 'u': MoveTo(_savedRow, _savedColumn); break;
            case 'r': SetRegion(first, numbers.ElementAtOrDefault(1)); break;
        }
    }

    private void SetRegion(int top, int bottom)
    {
        _top = Math.Clamp(top - 1, 0, _rows.Length - 1);
        _bottom = bottom == 0 ? _rows.Length - 1 : Math.Clamp(bottom - 1, _top, _rows.Length - 1);
        MoveTo(0, 0);
    }

    private void MoveTo(int row, int column)
    {
        _row = Math.Clamp(row, 0, _rows.Length - 1);
        _column = Math.Clamp(column, 0, _width - 1);
    }

    private void LineFeed()
    {
        if (_row == _bottom) Scroll(1);
        else _row = Math.Min(_row + 1, _rows.Length - 1);
    }

    /// <summary>The scrolling region up (down when negative).</summary>
    private void Scroll(int count)
    {
        ShiftRows(_top, count);
    }

    /// <summary>The rows from <paramref name="from" /> to the region's end moved up (down when negative); the freed ones are blank.</summary>
    private void ShiftRows(int from, int count)
    {
        if (from < _top || from > _bottom) return;

        for (var i = 0; i < Math.Min(Math.Abs(count), _bottom - from + 1); i++)
            if (count > 0)
            {
                Array.Copy(_rows, from + 1, _rows, from, _bottom - from);
                _rows[_bottom] = BlankRow();
            }
            else
            {
                Array.Copy(_rows, from, _rows, from + 1, _bottom - from);
                _rows[from] = BlankRow();
            }
    }

    /// <summary>The cells from the cursor on moved right (left when negative).</summary>
    private void ShiftCells(int count)
    {
        var row = _rows[_row];
        var at = Math.Min(_column, _width - 1);
        var moved = Math.Min(Math.Abs(count), _width - at);
        if (count > 0)
        {
            Array.Copy(row, at, row, at + moved, _width - at - moved);
            Fill(_row, at, at + moved);
        }
        else
        {
            Array.Copy(row, at + moved, row, at, _width - at - moved);
            Fill(_row, _width - moved, _width);
        }
    }

    private void EraseScreen(int what)
    {
        switch (what)
        {
            case 0:
                Fill(_row, _column, _width);
                Clear(_row + 1, _rows.Length - 1);
                break;
            case 1:
                Clear(0, _row - 1);
                Fill(_row, 0, _column + 1);
                break;
            case 2:
                Clear(0, _rows.Length - 1);
                break;
        }
    }

    private void EraseRow(int what)
    {
        Fill(_row, what == 0 ? _column : 0, what == 1 ? _column + 1 : _width);
    }

    private void Fill(int row, int from, int to)
    {
        var start = Math.Clamp(from, 0, _width);
        Array.Fill(_rows[row], ' ', start, Math.Max(0, Math.Min(to, _width) - start));
    }

    private void Clear(int from, int to)
    {
        for (var row = from; row <= to; row++) _rows[row] = BlankRow();
    }

    private char[][] Blank(int rows)
    {
        return Enumerable.Range(0, rows).Select(_ => BlankRow()).ToArray();
    }

    private char[] BlankRow()
    {
        var row = new char[_width];
        Array.Fill(row, ' ');
        return row;
    }

    /// <summary>Two cells: the East Asian scripts and what a surrogate pair holds (emoji mostly).</summary>
    private static bool IsWide(char c)
    {
        return c is >= '\u1100' and <= '\u115f' or >= '\u2e80' and <= '\ua4cf' or >= '\uac00' and <= '\ud7a3'
            or >= '\ud800' and <= '\udbff' or >= '\uf900' and <= '\ufaff' or >= '\ufe30' and <= '\ufe6f'
            or >= '\uff00' and <= '\uff60' or >= '\uffe0' and <= '\uffe6';
    }

    private enum State
    {
        Text,
        Escape,
        Control,
        String,
        StringEscape,
        Charset
    }
}
