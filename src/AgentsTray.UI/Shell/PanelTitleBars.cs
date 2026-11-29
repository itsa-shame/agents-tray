using AgentsTray.Core.Design;
using AgentsTray.Core.Platform;

namespace AgentsTray.UI.Shell;

/// <summary>
/// A panel window's title bar (settings, history), like an IDE dialog's: the robot mark in the accent text
/// colour (as in the card's title strip), then the title. MAUI's own title bar shows no icon without a
/// packaged app icon, so the panel windows set MAUI's TitleBar with the mark drawn by the tray icon raster.
/// </summary>
internal static class PanelTitleBars
{
    /// <summary>Pixels of the mark's image: crisp at 200 % in the 16 px icon box, smoothly scaled at 100 %.</summary>
    private const int IconPixels = 32;

    /// <summary>
    /// Windows' panel windows get the drawn title bar; elsewhere none, so the system's own shows the title (on Mac
    /// Catalyst MAUI's TitleBar sat in a strip too thin for it, above the window's close button, and macOS shows no
    /// icons in title bars anyway).
    /// </summary>
    public static TitleBar? For(HostOs os, string title, ThemeColors colors) => os == HostOs.Windows ? Create(title, colors) : null;

    public static TitleBar Create(string title, ThemeColors colors)
    {
        var bar = new TitleBar { Title = title, Icon = Icon(colors) };
        bar.SetDynamicResource(TitleBar.ForegroundColorProperty, "TextPrimaryColor");
        return bar;
    }

    /// <summary>A language change: the window and its title bar take the new title.</summary>
    public static void Rename(Window? window, string title)
    {
        if (window is null)
        {
            return;
        }

        window.Title = title;
        if (window.TitleBar is TitleBar bar)
        {
            bar.Title = title;
        }
    }

    /// <summary>A theme or accent change: the mark takes the new accent text colour.</summary>
    public static void Recolor(Window? window, ThemeColors colors)
    {
        if (window?.TitleBar is TitleBar bar)
        {
            bar.Icon = Icon(colors);
        }
    }

    private static ImageSource Icon(ThemeColors colors)
    {
        var png = PngEncoder.Encode(TrayIconRaster.Render(
            new TrayIconState(IconPixels, 0, 0, colors.IsLight, colors.AccentBase, Mark: colors.AccentText)));
        return ImageSource.FromStream(() => new MemoryStream(png));
    }
}
