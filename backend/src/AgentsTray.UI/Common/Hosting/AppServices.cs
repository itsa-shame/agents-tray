using AgentsTray.Backend;
using AgentsTray.Protocol;
using AgentsTray.UI.Common.Platform;
using AgentsTray.UI.Common.Shell;
using Microsoft.Extensions.Logging;

namespace AgentsTray.UI.Common.Hosting;

/// <summary>
///     What the tray runs on, one of each for the app's life: the backend (in this process for now: the saved state, or
///     a screenshot run's made-up one) and the dialogs. The UI reaches the backend only through <see cref="IBackend" />.
/// </summary>
public static class AppServices
{
    public static IServiceCollection AddAgentsTrayServices(this IServiceCollection services)
    {
        services.AddSingleton(OpenBackend);
        services.AddSingleton<IBackend>(provider => provider.GetRequiredService<LocalBackend>());
        services.AddSingleton<IDialogs, MauiDialogs>();
        return services;
    }

    /// <summary>
    ///     Opens the backend and starts its own work; from here on it answers the CLI's questions about a launch (until
    ///     then, and whenever its state is not the saved one, the CLI reads the database).
    /// </summary>
    private static LocalBackend OpenBackend(IServiceProvider provider)
    {
        var shell = provider.GetRequiredService<IPlatformShell>();
        var loggers = provider.GetRequiredService<ILoggerFactory>();
        var backend = BackendFactory.Open(new BackendOptions(shell.Os, shell.CliPath, Startup.Options.IsScreenshotRun),
            loggers);
        if (!Startup.Options.IsScreenshotRun)
        {
            Startup.AnswerLaunches(backend.AnswerLaunch, loggers.CreateLogger(typeof(AppServices)));
            backend.Start();
        }

        return backend;
    }
}
