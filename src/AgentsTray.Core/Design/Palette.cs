namespace AgentsTray.Core.Design;

public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    public Rgba WithAlpha(byte alpha) => this with { A = alpha };
}

/// <summary>The colour tokens of the design code (Windows 11 look on WinUI tokens; see AGENTS.md).</summary>
public sealed record ThemeColors(
    bool IsLight,
    bool UseAcrylic,
    Rgba SurfaceFill,
    Rgba SurfaceStroke,
    Rgba TextPrimary,
    Rgba TextSecondary,
    Rgba TextTertiary,
    Rgba TextDisabled,
    Rgba TextOnAccent,
    Rgba ControlFill,
    Rgba ControlFillHover,
    Rgba ControlStroke,
    Rgba SubtleFillHover,
    Rgba Divider,
    Rgba TrackFill,
    Rgba Critical,
    Rgba Caution,
    Rgba Success,
    Rgba AccentBase,
    Rgba AccentFill,
    Rgba AccentFillHover,
    Rgba AccentText,
    Rgba AccentArea,
    Rgba SelectionFill);

/// <summary>A port of the Rainmeter skins' Design.lua: Windows theme + accent → colour tokens.</summary>
public static class Palette
{
    /// <summary>The raw accent was too contrasty on the acrylic card; it fades toward the surface.</summary>
    public const double AccentSoftness = 0.25;

    private static readonly Rgba DefaultAccent = new(0, 120, 212);
    private static readonly Rgba White = new(255, 255, 255);
    private static readonly Rgba DarkSurface = new(32, 32, 32);

    public static ThemeColors For(bool light, bool transparency, Rgba? accent)
    {
        var accentBase = accent ?? DefaultAccent;
        var surface = light ? White : DarkSurface;
        var fill = Mix(light ? Shade(accentBase, -0.10) : Shade(accentBase, 0.40), surface, AccentSoftness);
        var text = Mix(light ? Shade(accentBase, -0.31) : Shade(accentBase, 0.66), surface, AccentSoftness / 2);
        var neutral = light ? LightTokens(transparency) : DarkTokens(transparency);
        return neutral with
        {
            AccentBase = accentBase,
            AccentFill = fill,
            AccentFillHover = fill.WithAlpha(230),
            AccentText = text,
            AccentArea = fill.WithAlpha(64),
            SelectionFill = fill.WithAlpha(96),
        };
    }

    /// <summary>HKCU\Software\Microsoft\Windows\DWM AccentColor is 0xAABBGGRR; 0 means missing.</summary>
    public static Rgba? FromAbgr(uint? value) =>
        value is null or 0 ? null : new Rgba((byte)(value & 0xFF), (byte)((value >> 8) & 0xFF), (byte)((value >> 16) & 0xFF));

    /// <summary>Windows 11 accent shades: lighter ones move toward white, darker ones toward black (in HSL).</summary>
    public static Rgba Shade(Rgba color, double step)
    {
        var (h, s, l) = ToHsl(color);
        var lightness = step > 0 ? l + (1 - l) * step : l * (1 + step);
        return FromHsl(h, s, Math.Clamp(lightness, 0, 1), color.A);
    }

    /// <summary><paramref name="color"/> moved toward <paramref name="target"/> by <paramref name="amount"/> (0..1).</summary>
    public static Rgba Mix(Rgba color, Rgba target, double amount)
    {
        var k = Math.Clamp(amount, 0, 1);
        byte Channel(byte from, byte to) => (byte)Math.Round(from + (to - from) * k, MidpointRounding.AwayFromZero);
        return new Rgba(Channel(color.R, target.R), Channel(color.G, target.G), Channel(color.B, target.B), color.A);
    }

    private static ThemeColors LightTokens(bool acrylic) => new(
        IsLight: true,
        UseAcrylic: acrylic,
        SurfaceFill: acrylic ? new Rgba(249, 249, 249, 40) : new Rgba(249, 249, 249, 242),
        SurfaceStroke: new Rgba(0, 0, 0, 26),
        TextPrimary: new Rgba(0, 0, 0, 228),
        TextSecondary: new Rgba(0, 0, 0, 158),
        TextTertiary: new Rgba(0, 0, 0, 114),
        TextDisabled: new Rgba(0, 0, 0, 92),
        TextOnAccent: new Rgba(255, 255, 255),
        ControlFill: new Rgba(255, 255, 255, 179),
        ControlFillHover: new Rgba(249, 249, 249, 128),
        ControlStroke: new Rgba(0, 0, 0, 15),
        SubtleFillHover: new Rgba(0, 0, 0, 9),
        Divider: new Rgba(0, 0, 0, 15),
        TrackFill: new Rgba(0, 0, 0, 24),
        Critical: new Rgba(196, 43, 28),
        Caution: new Rgba(157, 93, 0),
        Success: new Rgba(15, 123, 15),
        default, default, default, default, default, default);

    private static ThemeColors DarkTokens(bool acrylic) => new(
        IsLight: false,
        UseAcrylic: acrylic,
        SurfaceFill: acrylic ? new Rgba(32, 32, 32, 70) : new Rgba(44, 44, 44, 242),
        SurfaceStroke: new Rgba(117, 117, 117, 102),
        TextPrimary: new Rgba(255, 255, 255),
        TextSecondary: new Rgba(255, 255, 255, 197),
        TextTertiary: new Rgba(255, 255, 255, 135),
        TextDisabled: new Rgba(255, 255, 255, 93),
        TextOnAccent: new Rgba(0, 0, 0),
        ControlFill: new Rgba(255, 255, 255, 15),
        ControlFillHover: new Rgba(255, 255, 255, 21),
        ControlStroke: new Rgba(255, 255, 255, 18),
        SubtleFillHover: new Rgba(255, 255, 255, 15),
        Divider: new Rgba(255, 255, 255, 21),
        TrackFill: new Rgba(255, 255, 255, 40),
        Critical: new Rgba(255, 153, 164),
        Caution: new Rgba(252, 225, 0),
        Success: new Rgba(108, 203, 95),
        default, default, default, default, default, default);

    private static (double H, double S, double L) ToHsl(Rgba c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        var l = (max + min) / 2;
        if (max == min)
        {
            return (0, 0, l);
        }

        var d = max - min;
        var s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
        var h = max == r ? (g - b) / d + (g < b ? 6 : 0) : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
        return (h / 6, s, l);
    }

    private static Rgba FromHsl(double h, double s, double l, byte alpha)
    {
        if (s == 0)
        {
            var v = (byte)Math.Round(l * 255, MidpointRounding.AwayFromZero);
            return new Rgba(v, v, v, alpha);
        }

        var q = l < 0.5 ? l * (1 + s) : l + s - l * s;
        var p = 2 * l - q;
        byte Channel(double t) => (byte)Math.Round(HueToRgb(p, q, t) * 255, MidpointRounding.AwayFromZero);
        return new Rgba(Channel(h + 1.0 / 3), Channel(h), Channel(h - 1.0 / 3), alpha);
    }

    private static double HueToRgb(double p, double q, double t)
    {
        t = t < 0 ? t + 1 : t > 1 ? t - 1 : t;
        return t < 1.0 / 6 ? p + (q - p) * 6 * t
            : t < 0.5 ? q
            : t < 2.0 / 3 ? p + (q - p) * (2.0 / 3 - t) * 6
            : p;
    }
}
