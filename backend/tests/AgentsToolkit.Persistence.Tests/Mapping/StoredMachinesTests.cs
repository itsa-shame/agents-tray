using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Persistence.Mapping;

namespace AgentsToolkit.Persistence.Tests.Mapping;

/// <summary>The servers and folder mappings in the settings database: machines and folder_mappings.</summary>
public class StoredMachinesTests
{
    private const string Commit = "0123456789abcdef0123456789abcdef01234567";

    private static readonly Machine Build = Machine.Server("build-server", "Build server",
        new SshEndpoint("203.0.113.10", 2222, "agents-toolkit", null), "0.10.0+abc1234");

    private static readonly Machine Lab =
        Machine.Server("lab", "Lab", new SshEndpoint("server.example", 22, "agents-toolkit", null));

    [Fact]
    public void Servers_and_their_mappings_read_back_as_saved()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var config = defaults with
        {
            Machines = StoredMachines.None.With(Build).With(Lab),
            FolderMappings = FolderMappings.None.With(Site(db)).With(Site(db) with { MachineId = "lab" })
        };

        Assert.Equal(config, StoredSettings.RoundTrip(config, defaults));
        Save(db, config);
        Assert.Equal(["build-server", "lab"],
            SqliteProbe.Strings(db.File, "select machine_id from machines order by position"));
        Assert.Equal(["[\"bin/\",\"obj/\"]"],
            SqliteProbe.Strings(db.File, "select ignores from folder_mappings where machine_id = 'build-server'"));
        Assert.Equal(["lf"], SqliteProbe.Strings(db.File,
            "select line_endings from folder_mappings where machine_id = 'build-server'"));
    }

    [Fact]
    public void Removing_a_server_removes_its_mappings()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var config = defaults with
        {
            Machines = StoredMachines.None.With(Build).With(Lab),
            FolderMappings = FolderMappings.None.With(Site(db)).With(Site(db) with { MachineId = "lab" })
        };
        Save(db, config);

        Save(db, config with { Machines = config.Machines.Without("build-server") });

        var loaded = AppStorage.ReadConfig(db.Factory, defaults);
        Assert.Equal([Lab], loaded.Machines.Items);
        Assert.Equal(["lab"], loaded.FolderMappings.Items.Select(mapping => mapping.MachineId));
        Assert.Equal(1, SqliteProbe.Count(db.File, "folder_mappings"));
    }

    [Fact]
    public void A_mapping_of_a_machine_that_is_not_stored_is_not_written()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);

        Save(db, defaults with { FolderMappings = FolderMappings.None.With(Site(db)) });

        Assert.Equal(0, SqliteProbe.Count(db.File, "folder_mappings"));
        Assert.True(AppStorage.ReadConfig(db.Factory, defaults).FolderMappings.IsEmpty);
    }

    [Fact]
    public void A_row_that_does_not_read_is_dropped_and_bad_parts_fall_back()
    {
        using var db = new TestDatabase();
        var defaults = Defaults(db);
        var folder = Site(db).LocalFolder.Replace("'", "''");
        Save(db, defaults);
        SqliteProbe.Execute(db.File,
            "insert into machines (machine_id, position, name, address, port, user) values " +
            "('good', 0, 'Good', 'server.example', 22, 'agents-toolkit'), " +
            "('bad-address', 1, 'Bad', '-oProxyCommand=x', 22, 'agents-toolkit'), " +
            "('local', 2, 'Here', 'server.example', 22, 'agents-toolkit')");
        SqliteProbe.Execute(db.File,
            "insert into folder_mappings (machine_id, local_folder, server_folder, ignores, line_endings, exchanged_refs) " +
            $"values ('good', '{folder}', '/home/agents-toolkit/projects/site', 'not json', 'auto', " +
            $"'{{\"HEAD\":\"{Commit}\",\"refs/heads/a b\":\"{Commit}\",\"refs/heads/main\":\"short\"}}')");

        var loaded = AppStorage.ReadConfig(db.Factory, defaults);

        Assert.Equal(["good"], loaded.Machines.Items.Select(machine => machine.Id));
        var mapping = Assert.Single(loaded.FolderMappings.Items);
        Assert.Empty(mapping.Ignores);
        Assert.Equal(LineEndingChoice.None, mapping.LineEndings);
        Assert.Equal(new Dictionary<string, string> { ["HEAD"] = Commit }, mapping.ExchangedRefs);
    }

    private static FolderMapping Site(TestDatabase db)
    {
        return new FolderMapping("build-server", db.Dir.Combine("site"), "/home/agents-toolkit/projects/site-1a2b")
        {
            Ignores = ["bin/", "obj/"],
            LineEndings = LineEndingChoice.Lf,
            ExchangedRefs = new Dictionary<string, string> { ["HEAD"] = Commit, ["refs/heads/main"] = Commit }
        };
    }

    private static AppConfig Defaults(TestDatabase db)
    {
        return AppConfig.Defaults(db.Dir.Path);
    }

    private static void Save(TestDatabase db, AppConfig config)
    {
        db.Commit(work => AppConfigMapper.Write(work, config));
    }
}
