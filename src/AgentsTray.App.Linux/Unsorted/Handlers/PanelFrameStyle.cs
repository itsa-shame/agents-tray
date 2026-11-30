using System.Globalization;
using AgentsTray.Core.Design;
using Gtk;
using Window = Gtk.Window;

namespace AgentsTray.App.Linux.Handlers;

/// <summary>
///     The panel windows' frame (history, settings) as GNOME's own apps have it. The window manager's frame for an X11
///     window
///     is rounded only at the top, so GTK draws the frame itself (a header bar makes it client-side); GTK's own theme
///     rounds
///     only the top too, so the window is rounded at every corner here, its content clipped to those corners, and the
///     header
///     takes the page's colour and loses its shadow line. Called again when the theme changes.
/// </summary>
internal sealed class PanelFrameStyle
{
    private const string CssClass = "agents-tray-panel";
    private const int Radius = 12;

    /// <summary>GTK_STYLE_PROVIDER_PRIORITY_APPLICATION: over the theme, under the user's own CSS.</summary>
    private const uint ApplicationPriority = 600;

    private CssProvider? _provider;

    public void Apply(Window window, ThemeColors colors)
    {
        if (window.GetTitlebar() is null) window.SetTitlebar(HeaderBar.New());

        window.AddCssClass(CssClass);
        window.SetOverflow(Overflow.Hidden);
        if (_provider is null)
        {
            _provider = CssProvider.New();
            StyleContext.AddProviderForDisplay(window.GetDisplay(), _provider, ApplicationPriority);
        }

        var background = Css(colors.SurfaceFill.WithAlpha(255));
        var text = Css(colors.TextPrimary);
        _provider.LoadFromString(
            $"window.{CssClass}.csd {{ border-radius: {Radius}px; }}\n" +
            $"window.{CssClass}.csd headerbar {{ background: {background}; color: {text}; box-shadow: none; " +
            $"border-radius: {Radius}px {Radius}px 0 0; }}\n");
    }

    private static string Css(Rgba color)
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"rgba({color.R},{color.G},{color.B},{color.A / 255.0:0.###})");
    }
}