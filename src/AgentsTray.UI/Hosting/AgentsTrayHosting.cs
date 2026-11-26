using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.UI.Platform;
using AgentsTray.UI.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace AgentsTray.UI.Hosting;

public static class AgentsTrayHosting
{
    /// <summary>
    /// Registers the tray app's services with the head's platform shell. The head adds the app type
    /// itself (UseMauiApp&lt;AgentsTrayApp&gt; or the GTK4 backend's equivalent).
    /// </summary>
    public static MauiAppBuilder UseAgentsTray(this MauiAppBuilder builder, Func<FileLog, IPlatformShell> createShell)
    {
        var log = new FileLog(Path.Combine(AppPaths.Default().LogDir, "app.log"));
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            log.Error("unhandled exception", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            // The tray app must stay up; the error goes to the log with its type and message.
            log.Error("unobserved task exception", e.Exception);
            e.SetObserved();
        };

        builder.Services.AddSingleton(log);
        builder.Services.AddSingleton(_ => createShell(log));
        builder.Services.AddSingleton<TrayController>();
        return builder;
    }
}
