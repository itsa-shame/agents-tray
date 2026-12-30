using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.UI.Design;

/// <summary>
///     Publishes the design code's colours (Core Palette) as &lt;Token&gt;Color and &lt;Token&gt;Brush
///     resources, and the platform's fonts. XAML uses DynamicResource only, so a theme change repaints.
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

    public static Color ToColor(Rgba c)
    {
        return Color.FromRgba(c.R, c.G, c.B, c.A);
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

    public static void Apply(ResourceDictionary resources, ThemeColors colors)
    {
        foreach (var (name, pick) in Tokens)
        {
            var color = ToColor(pick(colors));
            resources[name + "Color"] = color;
            resources[name + "Brush"] = new SolidColorBrush(color);
        }

        // An agent mark with a colour of its own keeps it in every theme; the others use the text colour.
        foreach (var agent in AgentKinds.All)
            if (AgentMarks.For(agent).Brand is { } brand)
                resources[MarkFillKey(agent)] = new SolidColorBrush(ToColor(brand));

        // Tile backgrounds (TileColors): the theme's tint per colour, none transparent.
        foreach (var color in TileColors.All)
            resources[TileTintKey(color)] = new SolidColorBrush(TileTints.Tint(color, colors.IsLight) is { } tint
                ? ToColor(tint)
                : Colors.Transparent);

        // Invisible but not empty: an element filled with it still takes the pointer everywhere (a fully
        // transparent fill may not), so "no fill" buttons can be hit on their whole box.
        resources["HitFillBrush"] = new SolidColorBrush(Color.FromRgba(0, 0, 0, 1));

        // No colour at all, for strokes that show only in some states (set as a resource, see CardButton).
        resources["ClearBrush"] = new SolidColorBrush(Colors.Transparent);

        // Without acrylic (or where the platform has none) the card is opaque in the theme's colour.
        var solid = ToColor(colors.SurfaceFill.WithAlpha(255));
        resources["SurfaceSolidColor"] = solid;
        resources["SurfaceSolidBrush"] = new SolidColorBrush(solid);
    }

    /// <summary>
    ///     Segoe UI Variable on Windows; semibold comes from the Segoe UI Semibold family, because WinUI
    ///     does not resolve the variable font's named instances and MAUI has no semibold weight. The
    ///     system font elsewhere, with bold for strong text.
    /// </summary>
    public static void ApplyFonts(ResourceDictionary resources, HostOs os)
    {
        var windows = os == HostOs.Windows;
        resources["FontText"] = windows ? "Segoe UI Variable Text" : "";
        resources["FontTextStrong"] = windows ? "Segoe UI Semibold" : "";
        resources["FontDisplayStrong"] = windows ? "Segoe UI Semibold" : "";
        resources["StrongAttributes"] = windows ? FontAttributes.None : FontAttributes.Bold;
    }
}