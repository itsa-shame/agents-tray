using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Persistence;
using AgentsTray.UI.Common.Demo;
using Microsoft.Extensions.Logging;

namespace AgentsTray.UI.Common.Hosting;

/// <summary>
///     The state the tray runs on: this machine's settings and subscriptions (the database; an unsaved state when it
///     cannot be read), or made-up ones for screenshots, which come with their made-up card data.
/// </summary>
public sealed record AppSession(AppState State, DemoData? Demo)
{
    public static AppSession Open(StartupOptions options, HostOs os, ILogger<AppSession> logger)
    {
        if (!options.IsScreenshotRun) return new AppSession(OpenSaved(logger), null);

        var demo = new DemoData(os, DateTimeOffset.UtcNow);
        return new AppSession(demo.State(Language.En), demo);
    }

    private static AppState OpenSaved(ILogger logger)
    {
        var paths = AppPaths.Default();
        var configDefaults = AppConfig.Defaults(Host.HomeDirectory());
        var now = DateTimeOffset.UtcNow;
        try
        {
            var store = AppStorage.Open(paths, configDefaults, now, logger);
            var saved = new AppState(paths, AppStorage.ReadConfig(store, configDefaults),
                AppStorage.ReadAccounts(store, now), new DatabaseSettingsStore(store));
            // The CLI's launches are answered from this state, which is what the database holds; the state in
            // memory below is not, and the CLI reads the database itself then.
            Startup.AnswerLaunches(query => LaunchSettings.From(query, saved.Config, saved.Accounts), logger);
            return saved;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Answering "no subscriptions" and saving later would wipe them: this run keeps its changes in memory.
            logger.LogError(error, "settings: could not read the database, changes will not be saved");
            return new AppState(paths, configDefaults, AccountsState.Initial(now), new UnsavedSettingsStore());
        }
    }
}