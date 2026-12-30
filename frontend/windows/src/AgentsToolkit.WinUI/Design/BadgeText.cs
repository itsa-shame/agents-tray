namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     The badge's digits as rounded strokes on a 4×6 grid ("9+" for ten and more): legible at 5–8 px
///     without a font, and identical on every platform.
/// </summary>
internal sealed class BadgeText
{
    private const double GridWidth = 4;
    private const double GridHeight = 6;

    private static readonly Dictionary<char, (double X, double Y)[][]> Glyphs = new()
    {
        ['0'] = [[(1, 0), (3, 0), (4, 1), (4, 5), (3, 6), (1, 6), (0, 5), (0, 1), (1, 0)]],
        ['1'] = [[(0.8, 1.3), (2.4, 0), (2.4, 6)]],
        ['2'] = [[(0, 1), (1, 0), (3, 0), (4, 1), (4, 2.2), (0, 6), (4, 6)]],
        ['3'] = [[(0, 0), (4, 0), (1.8, 2.6), (3, 2.6), (4, 3.6), (4, 5), (3, 6), (1, 6), (0, 5)]],
        ['4'] = [[(3, 6), (3, 0), (0, 4.2), (4, 4.2)]],
        ['5'] = [[(4, 0), (0.3, 0), (0, 2.8), (3, 2.6), (4, 3.6), (4, 5), (3, 6), (0, 6)]],
        ['6'] =
        [
            [(3.6, 0), (1.6, 0.4), (0, 2.6), (0, 5), (1, 6), (3, 6), (4, 5), (4, 3.6), (3, 2.6), (1, 2.6), (0, 3.4)]
        ],
        ['7'] = [[(0, 0), (4, 0), (1.4, 6)]],
        ['8'] =
        [
            [(1, 0), (3, 0), (4, 0.9), (4, 1.9), (3, 2.8), (1, 2.8), (0, 1.9), (0, 0.9), (1, 0)],
            [(1, 2.8), (3, 2.8), (4, 3.8), (4, 5), (3, 6), (1, 6), (0, 5), (0, 3.8), (1, 2.8)]
        ],
        ['9'] =
        [
            [(0.4, 6), (2.4, 5.6), (4, 3.4), (4, 1), (3, 0), (1, 0), (0, 1), (0, 2.4), (1, 3.4), (3, 3.4), (4, 2.6)]
        ],
        ['+'] = [[(0.4, 3), (3.6, 3)], [(2, 1.4), (2, 4.6)]]
    };

    private readonly double _halfWidth;

    private readonly List<(double Ax, double Ay, double Bx, double By)> _strokes = [];

    public BadgeText(string label, double centerX, double centerY, double badgeDiameter)
    {
        // Two glyphs get a smaller cell so "9+" fits the disc.
        var height = badgeDiameter * (label.Length > 1 ? 0.40 : 0.52);
        var unit = height / GridHeight;
        var glyphWidth = GridWidth * unit;
        var spacing = unit * 1.6;
        var totalWidth = label.Length * glyphWidth + (label.Length - 1) * spacing;
        var left = centerX - totalWidth / 2;
        var top = centerY - height / 2;
        _halfWidth = Math.Max(0.5, unit * 0.58);
        foreach (var glyph in label)
        {
            foreach (var line in Glyphs.GetValueOrDefault(glyph, []))
                for (var i = 1; i < line.Length; i++)
                    _strokes.Add((left + line[i - 1].X * unit, top + line[i - 1].Y * unit, left + line[i].X * unit,
                        top + line[i].Y * unit));

            left += glyphWidth + spacing;
        }
    }

    public bool Contains(double x, double y)
    {
        return _strokes.Any(s => MarkGeometry.DistanceToSegment(x, y, s.Ax, s.Ay, s.Bx, s.By) <= _halfWidth);
    }
}