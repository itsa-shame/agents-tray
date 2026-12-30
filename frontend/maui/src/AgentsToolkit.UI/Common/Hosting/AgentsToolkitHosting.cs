using AgentsToolkit.Core.Logging;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.UI.Common.Platform;
using AgentsToolkit.UI.Common.Shell;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Logging;

namespace AgentsToolkit.UI.Common.Hosting;

public static class AgentsToolkitHosting
{
    /// <summary>
    ///     Registers the tray app's services with the head's platform shell, which <paramref name="createShell" /> builds
    ///     from the container (its ILoggerFactory, for one). The head adds the app type itself (UseMauiApp&lt;AgentsToolkitApp
    ///     &gt;
    ///     or the GTK4 backend's equivalent). Logging goes to the app's rolling files (<see cref="AppLogging" />).
    /// </summary>
    public static MauiAppBuilder UseAgentsToolkit(this MauiAppBuilder builder,
        Func<IServiceProvider, IPlatformShell> createShell)
    {
        var serilog = AppLogging.Create(AppPaths.Default().LogDir, "app");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => serilog.Dispose();
        builder.Logging.AddSerilog(serilog);

        // Before the container exists: the handlers write through the same Serilog logger.
        var logger = new SerilogLoggerFactory(serilog).CreateLogger(typeof(AgentsToolkitHosting));
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            logger.LogError(e.ExceptionObject as Exception, "unhandled exception");
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            // The tray app must stay up; the error goes to the log with its stack.
            logger.LogError(e.Exception, "unobserved task exception");
            e.SetObserved();
        };

        builder.Services.AddSingleton(createShell);
        builder.Services.AddAgentsToolkitServices();
        builder.Services.AddSingleton<TrayController>();
        return builder;
    }
}