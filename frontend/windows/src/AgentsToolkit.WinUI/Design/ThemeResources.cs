using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Color = Windows.UI.Color;

namespace AgentsToolkit.WinUI.Design;

/// <summary>
///     The design code's colours (<see cref="Palette" />) as brushes in the application's resources:
///     &lt;Token&gt;Brush, the agents' marks and the tile tints. Each brush is made once and recoloured on a theme
///     change, so everything that holds it repaints; XAML takes them as StaticResource, code through <see cref="Brush" />.
/// </summary>
public static class ThemeResources
{
    private static readonly (string Name, Func<ThemeColors, Rgba> Pick)[] Tokens =
    [
        ("SurfaceFill", c => c.SurfaceFill),
        ("SurfaceStroke", c => c.SurfaceStroke),
        ("TextPrimary", c => c.TextPrimary),
        ("TextSecondary", c => c.TextSecondary),
        ("TextTertiary", c => c.TextTertiary),
        ("TextDisabled", c => c.TextDisabled),
        ("TextOnAccent", c => c.TextOnAccent),
        ("ControlFill", c => c.ControlFill),
        ("ControlFillHover", c => c.ControlFillHover),
        ("ControlStroke", c => c.ControlStroke),
        ("SubtleFillHover", c => c.SubtleFillHover),
        ("Divider", c => c.Divider),
        ("TrackFill", c => c.TrackFill),
        ("Critical", c => c.Critical),
        ("Caution", c => c.Caution),
        ("Success", c => c.Success),
        ("AccentBase", c => c.AccentBase),
        ("AccentFill", c => c.AccentFill),
        ("AccentFillHover", c => c.AccentFillHover),
        ("AccentText", c => c.AccentText),
        ("AccentArea", c => c.AccentArea),
        ("SelectionFill", c => c.SelectionFill)
    ];

    private static ResourceDictionary? _resources;

    public static Color ToColor(Rgba c)
    {
        return Color.FromArgb(c.A, c.R, c.G, c.B);
    }

    /// <summary>The brush resource an agent's mark is filled with: its own colour's, else the text colour's.</summary>
    public static string MarkFillKey(AgentKind agent)
    {
        return AgentMarks.For(agent).Brand is null ? "TextPrimaryBrush" : $"Mark{AgentKinds.Code(agent)}Brush";
    }

    /// <summary>The brush resource behind a tile of that background colour (transparent for none).</summary>
    public static string TileTintKey(TileColor color)
    {
        return $"TileTint{color}Brush";
    }

    /// <summary>A brush by key; transparent before the first <see cref="Apply" /> or for an unknown key.</summary>
    public static Brush Brush(string key)
    {
        return _resources is not null && _resources.TryGetValue(key, out var value) && value is Brush brush
            ? brush
            : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
    }

    /// <summary>
    ///     Recolours the brushes for <paramref name="colors" />, making the ones that are not there yet. Runs before the
    ///     first window is built, so every StaticResource finds its brush.
    /// </summary>
    public static void Apply(ResourceDictionary resources, ThemeColors colors)
    {
        _resources = resources;
        foreach (var (name, pick) in Tokens) Set(resources, name + "Brush", ToColor(pick(colors)));

        // An agent mark with a colour of its own keeps it in every theme; the others use the text colour.
        foreach (var agent in AgentKinds.All)
            if (AgentMarks.For(agent).Brand is { } brand)
                Set(resources, MarkFillKey(agent), ToColor(brand));

        // Tile backgrounds (TileColors): the theme's tint per colour, none transparent.
        foreach (var color in TileColors.All)
            Set(resources, TileTintKey(color), TileTints.Tint(color, colors.IsLight) is { } tint
                ? ToColor(tint)
                : Color.FromArgb(0, 0, 0, 0));

        // Invisible but not empty: an element filled with it still takes the pointer on its whole box.
        Set(resources, "HitFillBrush", Color.FromArgb(1, 0, 0, 0));
        Set(resources, "ClearBrush", Color.FromArgb(0, 0, 0, 0));

        // Without acrylic the card is opaque in the theme's colour.
        Set(resources, "SurfaceSolidBrush", ToColor(colors.SurfaceFill.WithAlpha(255)));

        // Under a sheet: the window dims, a little less in the light theme.
        Set(resources, "ScrimBrush", Color.FromArgb(colors.IsLight ? (byte)0x4D : (byte)0x66, 0, 0, 0));
    }

    /// <summary>
    ///     Segoe UI Variable for text, semibold through FontWeight (WinUI resolves the variable font's weights itself).
    /// </summary>
    public static void ApplyFonts(ResourceDictionary resources)
    {
        resources["FontText"] = new FontFamily("Segoe UI Variable Text");
        resources["FontDisplay"] = new FontFamily("Segoe UI Variable Display");
    }

    private static void Set(ResourceDictionary resources, string key, Color color)
    {
        if (resources.TryGetValue(key, out var value) && value is SolidColorBrush brush)
            brush.Color = color;
        else
            resources[key] = new SolidColorBrush(color);
    }
}
