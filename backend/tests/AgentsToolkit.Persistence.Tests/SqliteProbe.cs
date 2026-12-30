using AgentsToolkit.Persistence.Mapping;
using Microsoft.Data.Sqlite;

namespace AgentsToolkit.Persistence.Tests;

/// <summary>Plain SQL against a test database, past EF Core; no pooling, so the temp folder can be deleted.</summary>
internal static class SqliteProbe
{
    public static List<string> Strings(string file, string sql)
    {
        using var connection = Open(file);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var values = new List<string>();
        while (reader.Read()) values.Add(reader.GetString(0));

        return values;
    }

    /// <param name="where">A condition on the rows to count, as SQL; null counts them all.</param>
    public static long Count(string file, string table, string? where = null)
    {
        using var connection = Open(file);
        using var command = connection.CreateCommand();
        command.CommandText = where is null ? $"select count(*) from {table}" : $"select count(*) from {table} where {where}";
        return (long)command.ExecuteScalar()!;
    }

    public static void Execute(string file, string sql)
    {
        using var connection = Open(file);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static SqliteConnection Open(string file)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            { DataSource = file, Pooling = false, ForeignKeys = true }.ToString());
        connection.Open();
        return connection;
    }
}
