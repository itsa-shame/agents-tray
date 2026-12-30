using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.Keys;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Legacy;
using AgentsToolkit.Persistence.Mapping;
using AgentsToolkit.Persistence.Repositories;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Persistence;

/// <summary>
///     The settings store as the app and the CLI open it: the database migrated (a damaged one moved aside and made
///     anew), then config.json and accounts.json of an earlier version imported once, and the setup tokens taken out
///     of what the import left (<see cref="LegacyTokenScrub" />).
/// </summary>
public static class AppStorage
{
    /// <param name="key">The database's key (<see cref="DatabaseKeys.For(AppPaths)" />).</param>
    /// <param name="defaults">What the import fills in for a value config.json does not have.</param>
    /// <exception cref="IOException">
    ///     The database cannot be opened or migrated (<see cref="StorageException" />), or accounts.json
    ///     cannot be read.
    /// </exception>
    public static IUnitOfWorkFactory Open(AppPaths paths, AppConfig defaults, DateTimeOffset now, ILogger logger,
        IDatabaseKey key)
    {
        var database = SecureDatabase.Open(paths, key, logger);
        MigrateOrRenew(database, logger);
        JsonImport.Run(database, paths, defaults, now, logger);
        LegacyTokenScrub.Run(paths, logger);
        return new UnitOfWorkFactory(database);
    }

    /// <summary>A plain copy of the database in a new file.</summary>
    /// <exception cref="StorageException">The database or its key cannot be read, or the copy not written.</exception>
    public static void Export(AppPaths paths, IDatabaseKey key, string target)
    {
        SecureDatabase.Export(paths, key, target);
    }

    /// <summary>The settings; the defaults while none are saved.</summary>
    public static AppConfig ReadConfig(IUnitOfWorkFactory store, AppConfig defaults)
    {
        using var work = store.Begin();
        return AppConfigMapper.Read(work, defaults) ?? defaults;
    }

    /// <summary>The subscriptions; the initial ones (the main subscription of each agent) while none are saved.</summary>
    public static AccountsState ReadAccounts(IUnitOfWorkFactory store, DateTimeOffset now)
    {
        using var work = store.Begin();
        return AccountsMapper.Read(work, now) ?? AccountsState.Initial(now);
    }

    /// <summary>A file that is not a database, or a damaged one, is moved aside: the settings start over.</summary>
    private static void MigrateOrRenew(AppDatabase database, ILogger logger)
    {
        try
        {
            database.Migrate(logger);
        }
        catch (StorageException error) when (database.IsUnreadable(error))
        {
            throw new StorageException(
                "The settings database does not open with its key. It is left as it is; to start over, move it away.",
                error.InnerException);
        }
        catch (StorageException error) when (AppDatabase.IsDamaged(error))
        {
            var aside = database.MoveAside();
            logger.LogWarning(error, "settings: the database was damaged, moved it to {File} and started over",
                Path.GetFileName(aside));
            database.Migrate(logger);
        }
    }
}
