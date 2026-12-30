using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     The tile backgrounds' tints. A tint fills the disc inside a tile's rings, behind the agent's mark: the hue at a
///     partial alpha, so it sits on the card's surface (acrylic or solid) in either theme and the mark stays readable on
///     it; dark themes get more, since a hue shows less on dark.
/// </summary>
public static class TileTints
{
    private const byte LightAlpha = 72;
    private const byte DarkAlpha = 96;

    /// <summary>The colour behind the tile in the theme; null for none.</summary>
    public static Rgba? Tint(TileColor color, bool light)
    {
        return Hue(color) is { } hue ? hue.WithAlpha(light ? LightAlpha : DarkAlpha) : null;
    }

    /// <summary>Windows' accent hues (Settings → Personalization → Colours), so the tints sit well with the system's.</summary>
    private static Rgba? Hue(TileColor color)
    {
        return color switch
        {
            TileColor.Red => new Rgba(232, 17, 35),
            TileColor.Orange => new Rgba(247, 99, 12),
            TileColor.Yellow => new Rgba(255, 185, 0),
            TileColor.Green => new Rgba(16, 137, 62),
            TileColor.Teal => new Rgba(0, 153, 188),
            TileColor.Blue => new Rgba(0, 120, 212),
            TileColor.Purple => new Rgba(135, 100, 184),
            TileColor.Pink => new Rgba(227, 0, 140),
            TileColor.Gray => new Rgba(122, 117, 116),
            _ => null
        };
    }
}
