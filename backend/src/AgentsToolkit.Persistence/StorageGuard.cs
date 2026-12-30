using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AgentsToolkit.Persistence;

/// <summary>Runs a database call and turns SQLite and EF Core update errors into <see cref="StorageException" />.</summary>
internal static class StorageGuard
{
    public static T Run<T>(Func<T> call)
    {
        try
        {
            return call();
        }
        catch (Exception error) when (error is SqliteException or DbUpdateException)
        {
            throw Wrap(error);
        }
    }

    public static void Run(Action call)
    {
        Run(() =>
        {
            call();
            return true;
        });
    }

    /// <summary>The message of the SQLite error behind it (an update error wraps one), after what failed.</summary>
    private static StorageException Wrap(Exception error)
    {
        var cause = error is DbUpdateException { InnerException: { } inner } ? inner : error;
        return new StorageException($"The settings database could not be read or written: {cause.Message}", error);
    }
}
