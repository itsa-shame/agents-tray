using System.Globalization;
using System.Text;

namespace AgentsTray.Core.Design;

/// <summary>One command of SVG path data with its numbers (arc flags as 0 or 1).</summary>
public sealed record PathSegment(char Command, IReadOnlyList<double> Args);

/// <summary>
/// Reads SVG path data and rewrites it for XAML. Exported icons use the compact SVG grammar
/// (<c>50.357-28.257.843</c> is three numbers; the arc flags in <c>0 013.046</c> are <c>0 1</c>
/// followed by <c>3.046</c>), and XAML path parsers neither read it alike nor draw every arc alike
/// (MAUI on Windows turns an arc whose radius is a hair too small into NaN, which crashes Direct2D).
/// <see cref="Simplify"/> therefore leaves only absolute <c>M L C Z</c>.
/// </summary>
public static class SvgPathData
{
    private const string Commands = "MmLlHhVvCcSsQqTtAaZz";

    /// <summary>The segments of <paramref name="data"/>; extra pairs after a move are lines, as SVG defines.</summary>
    public static IReadOnlyList<PathSegment> Parse(string data) => new Parser(data).Run();

    /// <summary>The same outline as absolute moves, lines and cubic curves, numbers rounded to 4 decimals.</summary>
    public static string Simplify(string data) => SvgPathSimplifier.Simplify(Parse(data));

    /// <summary>Numbers each command takes per segment.</summary>
    internal static int Arity(char command) => char.ToUpperInvariant(command) switch
    {
        'M' or 'L' or 'T' => 2,
        'H' or 'V' => 1,
        'S' or 'Q' => 4,
        'C' => 6,
        'A' => 7,
        _ => 0,
    };

    private sealed class Parser(string data)
    {
        private readonly List<PathSegment> _segments = [];
        private readonly List<double> _pending = [];
        private int _position;
        private char _command;
        private int _segmentsOfCommand;

        public List<PathSegment> Run()
        {
            while (SkipSeparators())
            {
                if (char.IsAsciiLetter(data[_position]))
                {
                    StartCommand(data[_position]);
                }
                else
                {
                    ReadArgument();
                }
            }

            EndCommand();
            return _segments.Count > 0 ? _segments : throw new FormatException("The path data is empty.");
        }

        private bool SkipSeparators()
        {
            while (_position < data.Length && (char.IsWhiteSpace(data[_position]) || data[_position] == ','))
            {
                _position++;
            }

            return _position < data.Length;
        }

        private void StartCommand(char c)
        {
            if (!Commands.Contains(c, StringComparison.Ordinal))
            {
                throw new FormatException($"Unknown path command '{c}' at {_position}.");
            }

            EndCommand();
            _command = c;
            _segmentsOfCommand = 0;
            _position++;
            if (Arity(c) == 0)
            {
                _segments.Add(new PathSegment(c, []));
                _segmentsOfCommand = 1;
            }
        }

        private void EndCommand()
        {
            if (_command != default && (_pending.Count > 0 || _segmentsOfCommand == 0))
            {
                throw new FormatException($"Path command '{_command}' is missing numbers.");
            }
        }

        private void ReadArgument()
        {
            var arity = _command == default ? 0 : Arity(_command);
            if (arity == 0)
            {
                throw new FormatException($"Unexpected number at {_position}.");
            }

            var isFlag = char.ToUpperInvariant(_command) == 'A' && _pending.Count is 3 or 4;
            _pending.Add(isFlag ? ReadFlag() : ReadNumber());
            if (_pending.Count == arity)
            {
                _segments.Add(new PathSegment(SegmentCommand(), [.. _pending]));
                _pending.Clear();
                _segmentsOfCommand++;
            }
        }

        /// <summary>Pairs after the first one of a move are lines (relative after a relative move).</summary>
        private char SegmentCommand() => _segmentsOfCommand > 0 && _command is 'M' or 'm'
            ? (_command == 'm' ? 'l' : 'L')
            : _command;

        private double ReadFlag()
        {
            var c = data[_position];
            if (c is not ('0' or '1'))
            {
                throw new FormatException($"An arc flag must be 0 or 1 at {_position}.");
            }

            _position++;
            return c - '0';
        }

        private double ReadNumber()
        {
            var start = _position;
            var text = new StringBuilder();
            if (_position < data.Length && data[_position] is '+' or '-')
            {
                text.Append(data[_position++]);
            }

            var digits = ReadDigits(text);
            if (_position < data.Length && data[_position] == '.')
            {
                text.Append(data[_position++]);
                digits += ReadDigits(text);
            }

            if (digits == 0)
            {
                throw new FormatException($"Expected a number at {start}.");
            }

            ReadExponent(text);
            var value = double.Parse(text.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture);
            return double.IsFinite(value) ? value : throw new FormatException($"The number at {start} is out of range.");
        }

        private int ReadDigits(StringBuilder text)
        {
            var count = 0;
            while (_position < data.Length && char.IsAsciiDigit(data[_position]))
            {
                text.Append(data[_position++]);
                count++;
            }

            return count;
        }

        private void ReadExponent(StringBuilder text)
        {
            if (_position >= data.Length || data[_position] is not ('e' or 'E'))
            {
                return;
            }

            var mark = _position;
            var exponent = new StringBuilder("e");
            _position++;
            if (_position < data.Length && data[_position] is '+' or '-')
            {
                exponent.Append(data[_position++]);
            }

            if (ReadDigits(exponent) == 0)
            {
                // Not an exponent after all: the 'e' belongs to whatever comes next.
                _position = mark;
                return;
            }

            text.Append(exponent);
        }
    }
}
