using Window = Gtk.Window;

namespace AgentsTray.App.Linux.Interop;

/// <summary>The GTK window behind a MAUI window.</summary>
internal static class PlatformWindows
{
    /// <summary>The GTK window behind <paramref name="window" />; null until MAUI has made it.</summary>
    public static Window? Native(this Microsoft.Maui.Controls.Window window)
    {
        return window.Handler?.PlatformView as Window;
    }
}
