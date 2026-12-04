using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AgentsTray.Persistence;

/// <summary>
///     The app's SQLite database (<see cref="Core.Paths.AppPaths.DatabaseFile" />): the settings and the subscriptions. The
///     app writes it while the CLI reads it: in WAL mode readers go on during a write, and a locked database is retried
///     for <see cref="BusyTimeoutSeconds" />. No connection pooling: a context's connection closes with it, so no
///     process keeps the file open between uses.
/// </summary>
public sealed class AppDatabase(string file)
{
    public string FilePath { get; } = file;

    /// <summary>
    ///     Short: a save runs on the UI thread, and only another writer (an import, a hand-opened sqlite3) can hold the
    ///     lock; WAL readers never do.
    /// </summary>
    public const int BusyTimeoutSeconds = 5;

    /// <summary>
    ///     The schema this build writes: the number of its migrations, kept in the file's <c>user_version</c> once they
    ///     are applied. A test keeps it in step with Storage\Migrations.
    /// </summary>
    public const int SchemaVersion = 1;

    private readonly string _connectionString = ConnectionString(file);
    private readonly DbContextOptions<AppDbContext> _options = Options(ConnectionString(file));

    /// <summary>
    ///     Creates the folder and the database when they are missing, applies the migrations it lacks and switches it to
    ///     WAL. A file already at <see cref="SchemaVersion" /> (or newer: a later version wrote it) is left as it is
    ///     without starting EF Core: the CLI opens the database on every agent launch. The app and the CLI both call it
    ///     before their first use; EF Core's migration lock lets one of them migrate at a time.
    /// </summary>
    /// <exception cref="StorageException">The file cannot be opened, is not a database, or a migration failed.</exception>
    public void Migrate()
    {
        if (Path.GetDirectoryName(FilePath) is { Length: > 0 } folder) Directory.CreateDirectory(folder);

        StorageGuard.Run(() =>
        {
            if (Pragma("user_version") >= SchemaVersion) return;

            using (var context = CreateContext())
            {
                context.Database.Migrate();
            }

            Pragma("journal_mode = wal");
            Pragma("user_version = " + SchemaVersion.ToString(CultureInfo.InvariantCulture));
        });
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
        return Options(ConnectionString(file));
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

    private static string ConnectionString(string file)
    {
        return new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            Pooling = false,
            DefaultTimeout = BusyTimeoutSeconds
        }.ToString();
    }
}
