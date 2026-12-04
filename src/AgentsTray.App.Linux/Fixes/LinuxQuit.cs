using Microsoft.Extensions.Logging;

using Application = Gio.Application;
using GtkApplicationHandler = Microsoft.Maui.Platforms.Linux.Gtk4.Handlers.ApplicationHandler;
using Window = Gtk.Window;

namespace AgentsTray.App.Linux.Fixes;

/// <summary>
///     Makes MAUI's Application.Quit end the app. Quit invokes the application handler's "Terminate" command,
///     which the GTK4 backend does not map: the app logged "exit" and kept running (its bus name, its card,
///     and after an uninstall a deleted executable). Quitting the GTK application ends its main loop, so
///     Program.Main returns and the process exits.
/// </summary>
internal static class LinuxQuit
{
    /// <summary>MAUI's ApplicationHandler.TerminateCommandKey (internal).</summary>
    private const string TerminateCommand = "Terminate";

    private static bool _registered;

    public static void Register()
    {
        if (_registered) return;

        _registered = true;
        GtkApplicationHandler.CommandMapper.AppendToMapping(TerminateCommand, (handler, application, _) =>
        {
            var gtkApplication = application.Windows
                .Select(window => (window.Handler?.PlatformView as Window)?.GetApplication())
                .FirstOrDefault(app => app is not null) as Application ?? Application.GetDefault();
            if (gtkApplication is null)
            {
                handler.MauiContext?.Services.GetService<ILoggerFactory>()?.CreateLogger(typeof(LinuxQuit))
                    .LogError("exit: no GTK application to quit; ending the process");
                Environment.Exit(0);
                return;
            }

            gtkApplication.Quit();
        });
    }
}