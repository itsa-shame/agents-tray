using System.Globalization;

namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     Draws the tray icon at its pixel size with 4×4 supersampling, so every platform gets the same
///     pixels without a graphics stack. The badge takes the place of the right antenna's ball (the face
///     stays whole); a transparent ring separates it from the head on any panel colour. It is
///     accent-coloured while any session works and grey when none does. The lamp takes the left antenna's ball the same
///     way: yellow while a session waits for the user, green when one has finished.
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
        for (var x = 0; x < size; x++)
            WritePixel(pixels, (y * size + x) * 4, Average(painter, x, y));

        return new IconBitmap(size, size, pixels);
    }

    public static string BadgeLabel(int sessions)
    {
        return sessions > 9 ? "9+" : sessions.ToString(CultureInfo.InvariantCulture);
    }

    private static (double R, double G, double B, double A) Average(Painter painter, int px, int py)
    {
        double r = 0, g = 0, b = 0, a = 0;
        for (var j = 0; j < Samples; j++)
        for (var i = 0; i < Samples; i++)
        {
            var color = painter.ColorAt(px + (i + 0.5) / Samples, py + (j + 0.5) / Samples);
            var alpha = color.A / 255.0;
            r += color.R * alpha;
            g += color.G * alpha;
            b += color.B * alpha;
            a += alpha;
        }

        const double count = Samples * Samples;
        return (r / count, g / count, b / count, a / count);
    }

    private static void WritePixel(byte[] pixels, int offset, (double R, double G, double B, double A) premultiplied)
    {
        var (r, g, b, a) = premultiplied;
        if (a <= 0) return;

        pixels[offset] = ToByte(r / a);
        pixels[offset + 1] = ToByte(g / a);
        pixels[offset + 2] = ToByte(b / a);
        pixels[offset + 3] = ToByte(a * 255);
    }

    private static byte ToByte(double value)
    {
        return (byte)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), 0, 255);
    }

    /// <summary>The colour of one sample point, in pixel coordinates.</summary>
    private sealed class Painter
    {
        private static readonly Rgba DarkMark = new(0x1B, 0x1B, 0x1B);
        private static readonly Rgba LightMark = new(255, 255, 255);
        private static readonly Rgba WaitingOnLight = new(0xE0, 0x7A, 0x00);
        private static readonly Rgba WaitingOnDark = new(0xFF, 0xB9, 0x00);
        private static readonly Rgba FinishedOnLight = new(0x0F, 0x8A, 0x3C);
        private static readonly Rgba FinishedOnDark = new(0x6C, 0xD9, 0x7E);

        /// <summary>The ring around the lamp, in shares of the badge's.</summary>
        private const double LampGap = 0.8;

        private readonly Rgba _badgeFill;
        private readonly Rgba _badgeText;
        private readonly double _centerX;
        private readonly double _centerY;
        private readonly double _gap;
        private readonly bool _hasBadge;
        private readonly bool _hollowBadge;
        private readonly Rgba _lamp;
        private readonly double _lampRadius;
        private readonly double _lampX;
        private readonly double _lampY;
        private readonly Rgba _mark;
        private readonly double _radius;
        private readonly double _scale;

        private readonly TrayIconState _state;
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
            _badgeText = state.Template ? Transparent :
                Luma(_badgeFill) > 150 ? new Rgba(0, 0, 0) : new Rgba(255, 255, 255);
            // A template icon cannot use colour: a waiting badge is drawn as a ring instead of a disc.
            _hollowBadge = state.Template && state.Working == 0;
            _text = new BadgeText(BadgeLabel(state.Sessions), _centerX, _centerY, diameter);
            // On the ball it replaces, or as close as the icon's edges let a bigger one.
            var (ballX, ballY, _) = RobotMark.Balls[0];
            _lampRadius = state.Lamp * state.Size;
            _lampX = Math.Max(_lampRadius, ballX / _scale);
            _lampY = Math.Max(_lampRadius, ballY / _scale);
            _lamp = state.Template ? _mark
                : state.Waiting > 0 ? state.LightPanel ? WaitingOnLight : WaitingOnDark
                : state.LightPanel ? FinishedOnLight : FinishedOnDark;
        }

        public Rgba ColorAt(double x, double y)
        {
            if (_hasBadge)
            {
                var distance = Math.Sqrt((x - _centerX) * (x - _centerX) + (y - _centerY) * (y - _centerY));
                if (distance <= _radius + _gap / 2) return BadgeColor(x, y, distance);
            }

            if (_lampRadius > 0)
            {
                var distance = Math.Sqrt((x - _lampX) * (x - _lampX) + (y - _lampY) * (y - _lampY));
                if (distance <= _lampRadius) return _lamp;

                if (distance <= _lampRadius + _gap * LampGap) return Transparent;
            }

            return RobotMark.Contains(x * _scale, y * _scale, _state.Face) ? _mark : Transparent;
        }

        private Rgba BadgeColor(double x, double y, double distance)
        {
            var inner = _radius - _gap / 2;
            if (distance > inner) return Transparent;

            if (_hollowBadge)
            {
                var ring = Math.Max(1.0, _state.Size / 12.0);
                return _text.Contains(x, y) || distance >= inner - ring ? _mark : Transparent;
            }

            return _text.Contains(x, y) ? _badgeText : _badgeFill;
        }

        private static double Luma(Rgba c)
        {
            return 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B;
        }
    }
}