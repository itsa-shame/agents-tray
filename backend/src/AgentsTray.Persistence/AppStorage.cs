using AgentsTray.Core.Paths;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Legacy;
using AgentsTray.Persistence.Mapping;
using AgentsTray.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Persistence;

/// <summary>
///     The settings store as the app and the CLI open it: the database migrated (a damaged one moved aside and made
///     anew), then config.json and accounts.json of an earlier version imported once, and the setup tokens taken out
///     of what the import left (<see cref="LegacyTokenScrub" />).
/// </summary>
public static class AppStorage
{
    private const int SqliteCorrupt = 11;
    private const int SqliteNotADatabase = 26;

    /// <param name="defaults">What the import fills in for a value config.json does not have.</param>
    /// <exception cref="IOException">
    ///     The database cannot be opened or migrated (<see cref="StorageException" />), or accounts.json
    ///     cannot be read.
    /// </exception>
    public static IUnitOfWorkFactory Open(AppPaths paths, AppConfig defaults, DateTimeOffset now, ILogger logger)
    {
        var database = new AppDatabase(paths.DatabaseFile);
        MigrateOrRenew(database, logger);
        JsonImport.Run(database, paths, defaults, now, logger);
        LegacyTokenScrub.Run(paths, logger);
        return new UnitOfWorkFactory(database);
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
        catch (StorageException error) when (error.InnerException is SqliteException
                                             {
                                                 SqliteErrorCode: SqliteNotADatabase or SqliteCorrupt
                                             })
        {
            var aside = database.MoveAside();
            logger.LogWarning(error, "settings: the database was damaged, moved it to {File} and started over",
                Path.GetFileName(aside));
            database.Migrate(logger);
        }
    }
}
