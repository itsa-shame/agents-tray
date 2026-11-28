using AgentsTray.Core.Paths;
using AgentsTray.UI.Hosting;
using Microsoft.Maui.Platforms.Linux.Gtk4.Platform;

namespace AgentsTray.App.Linux;

public sealed class Program : GtkMauiApplication
{
    /// <summary>
    /// The installer writes the desktop entry (stable Exec through the `current` link, Icon, StartupWMClass);
    /// the backend's own would name the resolved, timestamped folder and add a second launcher entry.
    /// </summary>
    protected override bool CreateDesktopEntry => false;

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public static void Main(string[] args)
    {
        // The single instance (and --render-icons) is settled before GTK starts.
        if (!Startup.Prepare(args, AppPaths.Default()))
        {
            return;
        }

        new Program().Run(args);
    }
}
