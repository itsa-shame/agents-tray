using AgentsTray.Core.Paths;
using AgentsTray.UI.Hosting;
using Microsoft.Maui.Platforms.Linux.Gtk4.Platform;

namespace AgentsTray.App.Linux;

public sealed class Program : GtkMauiApplication
{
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
