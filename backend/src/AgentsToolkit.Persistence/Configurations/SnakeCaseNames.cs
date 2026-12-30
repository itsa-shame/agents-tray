using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AgentsToolkit.Persistence.Configurations;

/// <summary>
///     Lower-case snake_case names in the schema: columns (<c>AccountId</c> → <c>account_id</c>), primary keys
///     (<c>pk_accounts</c>), foreign keys (<c>fk_default_accounts_accounts_account_id</c>) and indexes
///     (<c>ix_default_accounts_account_id</c>). The tables are named in their configurations.
/// </summary>
internal static class SnakeCaseNames
{
    /// <summary>Renames what the model holds once every configuration has run (the end of OnModelCreating).</summary>
    public static void Apply(IMutableModel model)
    {
        foreach (var entity in model.GetEntityTypes())
        {
            if (entity.GetTableName() is not { } table) continue;

            foreach (var property in entity.GetProperties()) property.SetColumnName(ToSnakeCase(property.Name));

            entity.FindPrimaryKey()?.SetName($"pk_{table}");
            foreach (var foreignKey in entity.GetForeignKeys())
                foreignKey.SetConstraintName(
                    $"fk_{table}_{foreignKey.PrincipalEntityType.GetTableName()}_{Columns(foreignKey.Properties)}");

            foreach (var index in entity.GetIndexes()) index.SetDatabaseName($"ix_{table}_{Columns(index.Properties)}");
        }
    }

    /// <summary>
    ///     <c>AccountId</c> → <c>account_id</c>, <c>IsMain</c> → <c>is_main</c>; a run of capitals stays one word
    ///     (<c>HTTPPort</c> → <c>http_port</c>).
    /// </summary>
    public static string ToSnakeCase(string name)
    {
        var builder = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var current = name[i];
            if (char.IsUpper(current) && i > 0 && StartsWord(name, i)) builder.Append('_');

            builder.Append(char.ToLowerInvariant(current));
        }

        return builder.ToString();
    }

    private static bool StartsWord(string name, int i)
    {
        var previous = name[i - 1];
        var nextIsLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
        return char.IsLower(previous) || char.IsDigit(previous) || (char.IsUpper(previous) && nextIsLower);
    }

    private static string Columns(IEnumerable<IReadOnlyProperty> properties)
    {
        return string.Join("_", properties.Select(property => ToSnakeCase(property.Name)));
    }
}
