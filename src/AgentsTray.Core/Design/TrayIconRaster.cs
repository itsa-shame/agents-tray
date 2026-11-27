using System.Globalization;

namespace AgentsTray.Core.Design;

/// <summary>What the tray icon shows: the robot head and, with sessions running, a count badge.</summary>
/// <param name="Size">Pixels per side.</param>
/// <param name="LightPanel">The taskbar or panel is light, so the mark is dark.</param>
/// <param name="Template">macOS menu-bar template: only alpha counts (the system colours it).</param>
/// <param name="Mark">The mark's own colour (a window's title-bar icon, like the card's accent mark); null = panel contrast.</param>
public sealed record TrayIconState(int Size, int Sessions, int Working, bool LightPanel, Rgba Accent, bool Template = false, Rgba? Mark = null);

/// <summary>Straight (not premultiplied) RGBA pixels, rows top to bottom.</summary>
public sealed record IconBitmap(int Width, int Height, byte[] Rgba)
{
    public Rgba Pixel(int x, int y)
    {
        var i = (y * Width + x) * 4;
        return new Rgba(Rgba[i], Rgba[i + 1], Rgba[i + 2], Rgba[i + 3]);
    }

    /// <summary>B, G, R, A per pixel (Windows icons).</summary>
    public byte[] ToBgra() => Swizzle(2, 1, 0, 3);

    /// <summary>A, R, G, B per pixel, i.e. ARGB32 in network byte order (StatusNotifierItem IconPixmap).</summary>
    public byte[] ToArgbBigEndian() => Swizzle(3, 0, 1, 2);

    private byte[] Swizzle(int first, int second, int third, int fourth)
    {
        var result = new byte[Rgba.Length];
        for (var i = 0; i < Rgba.Length; i += 4)
        {
            result[i] = Rgba[i + first];
            result[i + 1] = Rgba[i + second];
            result[i + 2] = Rgba[i + third];
            result[i + 3] = Rgba[i + fourth];
        }

        return result;
    }
}

/// <summary>
/// Draws the tray icon at its pixel size with 4×4 supersampling, so every platform gets the same
/// pixels without a graphics stack. The badge takes the place of the right antenna's ball (the face
/// stays whole); a transparent ring separates it from the head on any panel colour. It is
/// accent-coloured while any session works and grey when all of them wait.
/// </summary>
public static class TrayIconRaster
{
    public const double BadgeScale = 0.56;
    private const int Samples = 4;
    private static readonly Rgba Transparent = new(0, 0, 0, 0);

    public static IconBitmap Render(TrayIconState state)
    {
        var size = state.Size;
        var painter = new Painter(state);
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                WritePixel(pixels, (y * size + x) * 4, Average(painter, x, y));
            }
        }

        return new IconBitmap(size, size, pixels);
    }

    public static string BadgeLabel(int sessions) => sessions > 9 ? "9+" : sessions.ToString(CultureInfo.InvariantCulture);

    private static (double R, double G, double B, double A) Average(Painter painter, int px, int py)
    {
        double r = 0, g = 0, b = 0, a = 0;
        for (var j = 0; j < Samples; j++)
        {
            for (var i = 0; i < Samples; i++)
            {
                var color = painter.ColorAt(px + (i + 0.5) / Samples, py + (j + 0.5) / Samples);
                var alpha = color.A / 255.0;
                r += color.R * alpha;
                g += color.G * alpha;
                b += color.B * alpha;
                a += alpha;
            }
        }

        const double count = Samples * Samples;
        return (r / count, g / count, b / count, a / count);
    }

    private static void WritePixel(byte[] pixels, int offset, (double R, double G, double B, double A) premultiplied)
    {
        var (r, g, b, a) = premultiplied;
        if (a <= 0)
        {
            return;
        }

        pixels[offset] = ToByte(r / a);
        pixels[offset + 1] = ToByte(g / a);
        pixels[offset + 2] = ToByte(b / a);
        pixels[offset + 3] = ToByte(a * 255);
    }

    private static byte ToByte(double value) => (byte)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), 0, 255);

    /// <summary>The colour of one sample point, in pixel coordinates.</summary>
    private sealed class Painter
    {
        private static readonly Rgba DarkMark = new(0x1B, 0x1B, 0x1B);
        private static readonly Rgba LightMark = new(255, 255, 255);

        private readonly TrayIconState _state;
        private readonly double _scale;
        private readonly Rgba _mark;
        private readonly bool _hasBadge;
        private readonly double _centerX;
        private readonly double _centerY;
        private readonly double _radius;
        private readonly double _gap;
        private readonly Rgba _badgeFill;
        private readonly Rgba _badgeText;
        private readonly bool _hollowBadge;
        private readonly BadgeText _text;

        public Painter(TrayIconState state)
        {
            _state = state;
            _scale = RobotMark.DesignSize / state.Size;
            _mark = state.Template ? new Rgba(0, 0, 0)
                : state.Mark is { } own ? own.WithAlpha(255)
                : state.LightPanel ? DarkMark : LightMark;
            _hasBadge = state.Sessions > 0;
            var diameter = Math.Round(state.Size * BadgeScale);
            _radius = diameter / 2;
            _centerX = state.Size - _radius;
            _centerY = _radius;
            _gap = Math.Max(1.0, state.Size / 16.0);
            _badgeFill = state.Template ? _mark
                : state.Working > 0 ? state.Accent.WithAlpha(255)
                : state.LightPanel ? new Rgba(0x6B, 0x6B, 0x6B) : new Rgba(0xC2, 0xC2, 0xC2);
            _badgeText = state.Template ? Transparent : Luma(_badgeFill) > 150 ? new Rgba(0, 0, 0) : new Rgba(255, 255, 255);
            // A template icon cannot use colour: a waiting badge is drawn as a ring instead of a disc.
            _hollowBadge = state.Template && state.Working == 0;
            _text = new BadgeText(BadgeLabel(state.Sessions), _centerX, _centerY, diameter);
        }

        public Rgba ColorAt(double x, double y)
        {
            if (_hasBadge)
            {
                var distance = Math.Sqrt((x - _centerX) * (x - _centerX) + (y - _centerY) * (y - _centerY));
                if (distance <= _radius + _gap / 2)
                {
                    return BadgeColor(x, y, distance);
                }
            }

            return RobotMark.Contains(x * _scale, y * _scale) ? _mark : Transparent;
        }

        private Rgba BadgeColor(double x, double y, double distance)
        {
            var inner = _radius - _gap / 2;
            if (distance > inner)
            {
                return Transparent;
            }

            if (_hollowBadge)
            {
                var ring = Math.Max(1.0, _state.Size / 12.0);
                return _text.Contains(x, y) || distance >= inner - ring ? _mark : Transparent;
            }

            return _text.Contains(x, y) ? _badgeText : _badgeFill;
        }

        private static double Luma(Rgba c) => 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B;
    }
}
