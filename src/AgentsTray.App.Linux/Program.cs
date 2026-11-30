using AgentsTray.App.Linux.Interop;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.UI.Hosting;
using Microsoft.Maui.Platforms.Linux.Gtk4.Platform;

namespace AgentsTray.App.Linux;

public sealed class Program : GtkMauiApplication
{
    /// <summary>
    ///     The installer writes the desktop entry (stable Exec through the `current` link, Icon, StartupWMClass);
    ///     the backend's own would name the resolved, timestamped folder and add a second launcher entry.
    /// </summary>
    protected override bool CreateDesktopEntry => false;

    protected override MauiApp CreateMauiApp()
    {
        return MauiProgram.CreateMauiApp();
    }

    public static void Main(string[] args)
    {
        // The single instance (and --render-icons) is settled before GTK starts.
        if (!Startup.Prepare(args, AppPaths.Default())) return;

        // GNOME on Wayland: X11 through XWayland, where the card can ask for its place under the tray icon.
        if (LinuxPlacement.PrefersX11(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP"),
                Environment.GetEnvironmentVariable("XDG_SESSION_TYPE"), Environment.GetEnvironmentVariable("DISPLAY"),
                Environment.GetEnvironmentVariable("GDK_BACKEND")))
            X11Windows.UseX11Backend();

        // GTK gets no arguments: Startup has read the app's own, and GLib takes the first one as the program name, so a
        // start with --show named the window's WM_CLASS "--show" and the dock showed no icon. With none, GApplication
        // names the program after the application id, which the desktop entry's StartupWMClass is.
        new Program().Run([]);
    }
}