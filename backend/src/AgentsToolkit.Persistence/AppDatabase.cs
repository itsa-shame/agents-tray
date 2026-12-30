using System.Diagnostics;
using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Persistence;

/// <summary>
///     The app's SQLite database (<see cref="Core.Paths.AppPaths.DatabaseFile" />): the settings and the subscriptions. The
///     app writes it while the CLI reads it: in WAL mode readers go on during a write, and a locked database is retried
///     for <see cref="BusyTimeoutSeconds" />. No connection pooling: a context's connection closes with it, so no
///     process keeps the file open between uses.
/// </summary>
/// <param name="key">The file's key (<see cref="Core.Services.Settings.Keys.IDatabaseKey" />); null: it is not encrypted.</param>
public sealed class AppDatabase(string file, string? key = null)
{
    public string FilePath { get; } = file;

    /// <summary>
    ///     Short: a save runs on the UI thread, and only another writer (an import, a hand-opened sqlite3) can hold the
    ///     lock; WAL readers never do.
    /// </summary>
    public const int BusyTimeoutSeconds = 5;

    /// <summary>
    ///     The schema this build writes: the number of its migrations, kept in the file's <c>user_version</c> once they
    ///     are applied. A test keeps it in step with Migrations.
    /// </summary>
    public const int SchemaVersion = 14;

    private const int SqliteCorrupt = 11;
    private const int SqliteNotADatabase = 26;

    private readonly string _connectionString = ConnectionString(file, key);
    private readonly DbContextOptions<AppDbContext> _options = Options(ConnectionString(file, key));

    /// <summary><see cref="Migrate(ILogger)" /> without a log.</summary>
    /// <exception cref="StorageException">The file cannot be opened, is not a database, or a migration failed.</exception>
    public void Migrate()
    {
        Migrate(NullLogger.Instance);
    }

    /// <summary>
    ///     Creates the folder and the database when they are missing, applies the migrations it lacks, switches it to WAL
    ///     and compacts a file that was there before (<see cref="Compact" />). A file already at <see cref="SchemaVersion" /> (or newer: a later version wrote it) is left as it is
    ///     without starting EF Core: the CLI opens the database on every agent launch. The app and the CLI both call it
    ///     before their first use; EF Core's migration lock lets one of them migrate at a time. A migration (or a new
    ///     file) is logged with its schemas and how long it took, since an upgrade changes the user's settings file once
    ///     and the log is where a problem after it is traced back; an up-to-date file logs nothing.
    /// </summary>
    /// <exception cref="StorageException">The file cannot be opened, is not a database, or a migration failed.</exception>
    public void Migrate(ILogger logger)
    {
        if (Path.GetDirectoryName(FilePath) is { Length: > 0 } folder) Directory.CreateDirectory(folder);

        StorageGuard.Run(() =>
        {
            // Read before the first connection, which makes an empty file where there was none.
            var created = !File.Exists(FilePath) || new FileInfo(FilePath).Length == 0;
            var from = Pragma("user_version");
            if (from >= SchemaVersion) return;

            var started = Stopwatch.GetTimestamp();
            using (var context = CreateContext())
            {
                context.Database.Migrate();
            }

            Pragma("journal_mode = wal");
            if (!created) Compact(logger);
            Pragma("user_version = " + SchemaVersion.ToString(CultureInfo.InvariantCulture));
            LogMigrated(logger, created ? null : from, Stopwatch.GetElapsedTime(started));
        });
    }

    /// <summary>
    ///     Whether the file is damaged past reading. An encrypted one whose key is wrong looks as if it were no database:
    ///     that is told apart (<see cref="IsUnreadable" />), or the settings would be thrown away with it.
    /// </summary>
    internal static bool IsDamaged(StorageException error)
    {
        return error.InnerException is SqliteException { SqliteErrorCode: SqliteCorrupt or SqliteNotADatabase };
    }

    /// <summary>Whether the error may mean a wrong key of this file.</summary>
    internal bool IsUnreadable(StorageException error)
    {
        return key is not null && error.InnerException is SqliteException { SqliteErrorCode: SqliteNotADatabase };
    }

    internal AppDbContext CreateContext()
    {
        return new AppDbContext(_options);
    }

    /// <summary>
    ///     Moves the file, with its WAL files, to <c>&lt;file&gt;.corrupt-&lt;time&gt;</c> so a new one can take its place.
    /// </summary>
    /// <returns>Where the file went.</returns>
    internal string MoveAside()
    {
        var aside = $"{FilePath}.corrupt-{DateTime.UtcNow:yyyyMMddHHmmss}";
        File.Move(FilePath, aside, true);
        foreach (var suffix in new[] { "-wal", "-shm" })
            if (File.Exists(FilePath + suffix))
                File.Move(FilePath + suffix, aside + suffix, true);

        return aside;
    }

    /// <summary>The options of a context on the file (the design-time factory's too).</summary>
    internal static DbContextOptions<AppDbContext> OptionsFor(string file)
    {
        return Options(ConnectionString(file, null));
    }

    /// <param name="from">The file's schema before; null: the file was made now.</param>
    private static void LogMigrated(ILogger logger, long? from, TimeSpan took)
    {
        var milliseconds = (long)took.TotalMilliseconds;
        if (from is { } before)
            logger.LogInformation("settings database: migrated schema {From} -> {To} in {Milliseconds} ms", before,
                SchemaVersion, milliseconds);
        else
            logger.LogInformation("settings database: created schema {To} in {Milliseconds} ms", SchemaVersion,
                milliseconds);
    }

    /// <summary>
    ///     Rewrites a migrated file without its free pages and empties the WAL: what a migration dropped (schema 8: the
    ///     encrypted setup tokens of the column <c>accounts.protected_token</c>) leaves the file instead of staying in
    ///     pages SQLite has not reused yet. A file another process keeps busy past the busy timeout stays as it is,
    ///     logged: the migration itself is done, and a failed compaction must not stop the app.
    /// </summary>
    private void Compact(ILogger logger)
    {
        try
        {
            Execute("vacuum");
            Pragma("wal_checkpoint(truncate)");
        }
        catch (SqliteException error)
        {
            logger.LogWarning(error, "settings database: migrated, but could not compact it");
        }
    }

    /// <summary>Runs a statement on a plain connection, past EF Core.</summary>
    private void Execute(string sql)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Runs a pragma on a plain connection, past EF Core; its first value, as a number (0 when it has none).</summary>
    private long Pragma(string pragma)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "pragma " + pragma;
        return command.ExecuteScalar() is long value ? value : 0;
    }

    private static DbContextOptions<AppDbContext> Options(string connectionString)
    {
        return new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;
    }

    /// <summary>An open connection past EF Core.</summary>
    internal static SqliteConnection Connect(string file, string? key)
    {
        var connection = new SqliteConnection(ConnectionString(file, key));
        connection.Open();
        return connection;
    }

    /// <summary>The key as SQLite takes it: the 256 bits themselves, so no connection spends time deriving them.</summary>
    internal static string Password(string key)
    {
        return "raw:" + key;
    }

    private static string ConnectionString(string file, string? key)
    {
        return new SqliteConnectionStringBuilder
        {
            Password = key is null ? "" : Password(key),
            DataSource = file,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            Pooling = false,
            DefaultTimeout = BusyTimeoutSeconds
        }.ToString();
    }
}
