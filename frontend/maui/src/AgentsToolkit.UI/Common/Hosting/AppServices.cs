using AgentsToolkit.Client;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Protocol;
using AgentsToolkit.UI.Common.Platform;
using AgentsToolkit.UI.Common.Shell;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.UI.Common.Hosting;

/// <summary>
///     What the tray runs on, one of each for the app's life: the backend (its own process, started beside the CLI when
///     it is not running; a screenshot run starts a made-up one of its own) and the dialogs. The UI reaches the backend
///     only through <see cref="IBackend" />.
/// </summary>
public static class AppServices
{
    /// <summary>How long the tray's exit waits for the backend to confirm its own.</summary>
    public static readonly TimeSpan ShutdownWait = TimeSpan.FromSeconds(1);

    public static IServiceCollection AddAgentsToolkitServices(this IServiceCollection services)
    {
        services.AddSingleton(Connect);
        services.AddSingleton<IBackend>(provider => provider.GetRequiredService<RemoteBackend>());
        services.AddSingleton<IDialogs, MauiDialogs>();
        return services;
    }

    /// <summary>
    ///     Connects before the UI is built (the card's texts need the settings). A backend that cannot be reached ends the
    ///     start: the log says why.
    /// </summary>
    private static RemoteBackend Connect(IServiceProvider provider)
    {
        var shell = provider.GetRequiredService<IPlatformShell>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AppServices));
        var options = Options(shell.BackendPath, shell.CliPath, Startup.Options.IsScreenshotRun);
        try
        {
            return RemoteBackend.ConnectAsync(options, logger).GetAwaiter().GetResult();
        }
        catch (BackendException error)
        {
            logger.LogError(error, "backend: could not connect");
            throw;
        }
    }

    /// <summary>
    ///     The backend in the data folder's <c>backend</c> folder, started from <paramref name="executable" /> and told where
    ///     the CLI is; for screenshots a made-up one in a folder of its own, so a running tray's backend is left alone.
    /// </summary>
    public static BackendClientOptions Options(string executable, string cliPath, bool screenshots)
    {
        if (!screenshots)
            return new BackendClientOptions(Path.Combine(AppPaths.Default().DataDir, BackendProtocol.InstanceFolder),
                "agents-toolkit", executable, ["--cli", cliPath]);

        var folder = Path.Combine(Path.GetTempPath(), "AgentsToolkit-demo-" + Environment.ProcessId);
        return new BackendClientOptions(folder, "agents-toolkit --screenshots", executable,
            ["--demo", "--instance", folder, "--cli", cliPath]);
    }
}
