using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Entities.Accounts;
using AgentsToolkit.Persistence.Entities.Launch;
using Microsoft.Data.Sqlite;
using AgentsToolkit.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AgentsToolkit.Persistence.Tests;

public class SchemaConstraintTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void General_settings_hold_one_row()
    {
        using var dir = new TempDir();
        var database = Migrated(dir);

        var error = Assert.Throws<SqliteException>(() => SqliteProbe.Execute(database.FilePath,
            "insert into general_settings (id, language, terminal, default_agent) values (2, 'en', 'newWindow', 'claude')"));

        Assert.Contains("ck_general_settings_single_row", error.Message);
    }

    [Fact]
    public void A_history_folder_is_pinned_or_hidden()
    {
        using var dir = new TempDir();
        var database = Migrated(dir);

        var error = Assert.Throws<SqliteException>(() => SqliteProbe.Execute(database.FilePath,
            "insert into history_folders (folder, kind, position) values ('D:\\site', 'starred', 0)"));

        Assert.Contains("ck_history_folders_kind", error.Message);
    }

    /// <summary>
    ///     Schema 5: a default may name a server's subscription, which accounts never hold, so the row has no foreign key;
    ///     a default naming a subscription of this computer that is gone reads as the agent's main one.
    /// </summary>
    [Fact]
    public void A_default_naming_a_removed_subscription_reads_as_the_main_one()
    {
        using var dir = new TempDir();
        var database = Migrated(dir);
        using (var context = database.CreateContext())
        {
            context.Accounts.Add(new AccountEntity { AccountId = "work", Agent = "claude", Name = "Work", CreatedAt = Now });
            context.DefaultAccounts.Add(new DefaultAccountEntity { Agent = "claude", AccountId = "work" });
            context.SaveChanges();
        }

        using (var context = database.CreateContext())
        {
            context.Accounts.Where(row => row.AccountId == "work").ExecuteDelete();
        }

        Assert.Equal(1, SqliteProbe.Count(database.FilePath, "default_accounts"));
        Assert.Equal(Domain.Accounts.AccountsState.MainId,
            AppStorage.ReadAccounts(new UnitOfWorkFactory(database), Now).Default.Id);
    }

    [Fact]
    public void Removing_an_agents_launch_row_removes_its_configurations_and_choices()
    {
        using var dir = new TempDir();
        var database = Migrated(dir);
        using (var context = database.CreateContext())
        {
            context.LaunchAgents.Add(new LaunchAgentEntity { Agent = "claude", DefaultConfigId = "plan" });
            context.LaunchConfigs.Add(new LaunchConfigEntity
            {
                Agent = "claude", ConfigId = "plan", Name = "Plan",
                Arguments = [new LaunchArgumentEntity { Position = 0, Flag = "--permission-mode", Value = "plan" }],
                Variables = [new LaunchVariableEntity { Position = 0, Name = "MAX_THINKING_TOKENS", Value = "1000" }]
            });
            context.LaunchChoices.Add(new LaunchChoiceEntity { Agent = "claude", AccountId = "work", ConfigId = "" });
            context.SaveChanges();
        }

        Assert.Equal(1, SqliteProbe.Count(database.FilePath, "launch_arguments"));
        using (var context = database.CreateContext())
        {
            context.LaunchAgents.Where(row => row.Agent == "claude").ExecuteDelete();
        }

        foreach (var table in new[] { "launch_configs", "launch_arguments", "launch_variables", "launch_choices" })
            Assert.Equal(0, SqliteProbe.Count(database.FilePath, table));
    }

    private static AppDatabase Migrated(TempDir dir)
    {
        var database = new AppDatabase(dir.Combine("agents-tray.db"));
        database.Migrate();
        return database;
    }
}
