using AgentsToolkit.Core.Paths;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Mapping;
using AgentsToolkit.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Persistence.Legacy;

/// <summary>
///     The one move of config.json and accounts.json, from the versions before the database, into it. A file is
///     imported only while the database has none of its part (no general settings, no subscriptions), then renamed to
///     <c>*.imported</c>: kept for a way back, read no more. The check and the writes run in one write transaction, so
///     the app and the CLI starting together import once.
/// </summary>
internal static class JsonImport
{
    public const string ImportedSuffix = ".imported";

    /// <returns>The files imported (and renamed, unless the rename failed).</returns>
    public static IReadOnlyList<string> Run(AppDatabase database, AppPaths paths, AppConfig defaults,
        DateTimeOffset now, ILogger logger)
    {
        // The usual case, once imported: nothing to look at, so no write transaction on every start.
        if (!File.Exists(paths.ConfigFile) && !File.Exists(paths.AccountsFile)) return [];

        var imported = StorageGuard.Run(() => Import(database, paths, defaults, now));
        foreach (var file in imported) Rename(file, logger);

        return imported;
    }

    private static List<string> Import(AppDatabase database, AppPaths paths, AppConfig defaults, DateTimeOffset now)
    {
        var context = database.CreateContext();
        using var work = new UnitOfWork(context);
        // Microsoft.Data.Sqlite begins it IMMEDIATE: a second process waits here instead of importing again.
        using var transaction = context.Database.BeginTransaction();
        var imported = new List<string>();
        if (work.GeneralSettings.Get() is null && File.Exists(paths.ConfigFile))
        {
            AppConfigMapper.Write(work, new LegacyConfigFile(paths.ConfigFile).Load(defaults));
            imported.Add(paths.ConfigFile);
        }

        if (work.Accounts.FindAll().Count == 0 && File.Exists(paths.AccountsFile))
        {
            AccountsMapper.Write(work, new LegacyAccountsFile(paths.AccountsFile).Load(now));
            imported.Add(paths.AccountsFile);
        }

        work.Commit();
        transaction.Commit();
        return imported;
    }

    /// <summary>
    ///     A file that cannot be renamed stays: the database has its part now, so it is not imported again. A broken
    ///     accounts.json is gone already: its reader kept it aside as <c>accounts.json.corrupt-&lt;time&gt;</c>.
    /// </summary>
    private static void Rename(string file, ILogger logger)
    {
        try
        {
            if (!File.Exists(file)) return;

            File.Move(file, file + ImportedSuffix, true);
            logger.LogInformation("settings: imported {File} into the database", Path.GetFileName(file));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "settings: imported {File}, but could not rename it", Path.GetFileName(file));
        }
    }
}
