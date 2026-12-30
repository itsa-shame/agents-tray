using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Settings.Keys;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.State;

/// <summary>
///     The settings and subscriptions the backend runs on, and whether they are the saved ones: read from the database,
///     or — when it cannot be read — the defaults kept in memory, so a later save never wipes what the file holds.
/// </summary>
public sealed record OpenedState(AppState State, bool Saved)
{
    /// <param name="dataDir">The data folder; null = the user's.</param>
    public static OpenedState OpenSaved(ILogger logger, string? dataDir = null)
    {
        var paths = dataDir is null ? AppPaths.Default() : new AppPaths(dataDir);
        var configDefaults = AppConfig.Defaults(Host.HomeDirectory());
        var now = DateTimeOffset.UtcNow;
        try
        {
            var store = AppStorage.Open(paths, configDefaults, now, logger, DatabaseKeys.For(paths));
            return new OpenedState(new AppState(paths, AppStorage.ReadConfig(store, configDefaults),
                AppStorage.ReadAccounts(store, now), new DatabaseSettingsStore(store)), true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Answering "no subscriptions" and saving later would wipe them: this run keeps its changes in memory.
            logger.LogError(error, "settings: could not read the database, changes will not be saved");
            return new OpenedState(
                new AppState(paths, configDefaults, AccountsState.Initial(now), new UnsavedSettingsStore()), false);
        }
    }
}
