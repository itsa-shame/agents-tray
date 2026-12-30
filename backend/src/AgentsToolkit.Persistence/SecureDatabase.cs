using System.Diagnostics;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Settings.Keys;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Persistence;

/// <summary>
///     The encrypted settings database (<see cref="AppPaths.DatabaseFile" />) with its key: made at the first start, from the
///     plain one of 0.13.0 and before when there is one (<see cref="AppPaths.PlainDatabaseFile" />), which then goes. It has
///     a name of its own because an older version takes an encrypted file for a damaged one and starts over.
/// </summary>
internal static class SecureDatabase
{
    private const string MissingKey =
        "The key of the settings database is not available (its key store may be locked, or the data folder came from another computer or user). The settings are left as they are.";

    /// <summary>Stays once made: deleting it would let two processes hold it, each its own file.</summary>
    private const string LockFile = "settings.lock";

    /// <summary>How long another process may take to make the database.</summary>
    private static readonly TimeSpan LockTime = TimeSpan.FromSeconds(15);

    /// <exception cref="StorageException">The key is not available, or the plain database could not be converted.</exception>
    /// <exception cref="IOException">The data folder cannot be written.</exception>
    public static AppDatabase Open(AppPaths paths, IDatabaseKey key, ILogger logger)
    {
        if (!File.Exists(paths.DatabaseFile))
        {
            Directory.CreateDirectory(paths.DataDir);
            using (TakeLock(Path.Combine(paths.DataDir, LockFile)))
            {
                if (!File.Exists(paths.DatabaseFile)) return Make(paths, key.GetOrCreate(), logger);
            }
        }

        var database = new AppDatabase(paths.DatabaseFile, key.Existing() ?? throw new StorageException(MissingKey, null));
        // Left by a conversion while another process held it; one written later is an older version's own.
        if (File.Exists(paths.PlainDatabaseFile) &&
            File.GetLastWriteTimeUtc(paths.PlainDatabaseFile) <= File.GetCreationTimeUtc(paths.DatabaseFile))
            RemovePlain(paths.PlainDatabaseFile, logger);
        return database;
    }

    /// <summary>A plain copy of the database, for a look with <c>sqlite3</c>.</summary>
    /// <exception cref="StorageException">The database or its key cannot be read, or the copy not written.</exception>
    public static void Export(AppPaths paths, IDatabaseKey key, string target)
    {
        var secret = key.Existing() ?? throw new StorageException(MissingKey, null);
        StorageGuard.Run(() =>
        {
            using (var connection = AppDatabase.Connect(paths.DatabaseFile, secret)) CopyInto(connection, target);
            using var copy = AppDatabase.Connect(target, secret);
            Execute(copy, "pragma rekey = ''");
        });
    }

    private static AppDatabase Make(AppPaths paths, string key, ILogger logger)
    {
        var database = new AppDatabase(paths.DatabaseFile, key);
        if (!File.Exists(paths.PlainDatabaseFile)) return database;

        var made = paths.DatabaseFile + ".new";
        SharedFile.TryDelete(made);
        try
        {
            var watch = Stopwatch.StartNew();
            Convert(paths.PlainDatabaseFile, made, key);
            File.Move(made, paths.DatabaseFile);
            RemovePlain(paths.PlainDatabaseFile, logger);
            logger.LogInformation("settings database: encrypted in {Milliseconds} ms", watch.ElapsedMilliseconds);
        }
        catch (StorageException error) when (AppDatabase.IsDamaged(error))
        {
            var aside = new AppDatabase(paths.PlainDatabaseFile).MoveAside();
            logger.LogWarning(error, "settings: the database was damaged, moved it to {File} and started over",
                Path.GetFileName(aside));
        }
        finally
        {
            SharedFile.TryDelete(made);
        }

        return database;
    }

    /// <summary>The plain database, with what its WAL holds, as an encrypted one that reads back whole.</summary>
    private static void Convert(string plain, string made, string key)
    {
        StorageGuard.Run(() =>
        {
            using (var connection = AppDatabase.Connect(plain, null)) CopyInto(connection, made);
            using (var copy = AppDatabase.Connect(made, null)) Execute(copy, $"pragma rekey = '{AppDatabase.Password(key)}'");
            using var check = AppDatabase.Connect(made, key);
            if (Execute(check, "pragma integrity_check") as string != "ok")
                throw new StorageException("The encrypted settings database does not read back.", null);

            Execute(check, "pragma journal_mode = wal");
        });
    }

    private static void CopyInto(SqliteConnection connection, string target)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "vacuum into $target";
        command.Parameters.AddWithValue("$target", target);
        command.ExecuteNonQuery();
    }

    private static object? Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    private static void RemovePlain(string file, ILogger logger)
    {
        foreach (var suffix in new[] { "-wal", "-shm", "" })
            if (File.Exists(file + suffix) && !SharedFile.TryDelete(file + suffix))
                logger.LogWarning("settings database: the plain {File} is in use and stays until the next start",
                    Path.GetFileName(file + suffix));
    }

    private static FileStream TakeLock(string file)
    {
        var watch = Stopwatch.StartNew();
        while (true)
            try
            {
                return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (watch.Elapsed < LockTime)
            {
                Thread.Sleep(50);
            }
    }
}
