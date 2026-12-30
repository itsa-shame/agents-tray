using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Tests.Config.Machines;

public class MachinesTests
{
    private static readonly SshEndpoint Endpoint = new("203.0.113.10", 22, "agents-toolkit", null);
    private static readonly Machine Build = Machine.Server("build-server", "Build server", Endpoint);
    private static readonly Machine Lab = Machine.Server("lab", "Lab", Endpoint with { Address = "server.example" });

    [Fact]
    public void This_computer_has_the_well_known_id_and_no_endpoint()
    {
        var local = Machine.Local("workstation");

        Assert.True(local.IsLocal);
        Assert.Equal(MachineIds.Local, local.Id);
        Assert.Null(local.Endpoint);
        Assert.False(Build.IsLocal);
        Assert.Equal(Endpoint, Build.Endpoint);
    }

    [Theory]
    [InlineData("build box", "build box")]
    [InlineData("  сборка  ", "сборка")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("two\nlines", null)]
    [InlineData("tab\there", null)]
    [InlineData(null, null)]
    public void A_server_name_is_trimmed_one_line_and_at_most_40(string? name, string? stored)
    {
        Assert.Equal(stored, Machine.CheckedName(name));
        Assert.Equal(new string('x', 40), Machine.CheckedName(new string('x', 40)));
        Assert.Null(Machine.CheckedName(new string('x', 41)));
    }

    [Fact]
    public void This_computer_is_never_stored_and_an_id_is_kept_once()
    {
        var stored = new StoredMachines([Machine.Local("workstation"), Build, Build with { Name = "Other" }, Lab]);

        Assert.Equal([Build, Lab], stored.Items);
        Assert.Null(stored.Find(MachineIds.Local));
        Assert.Null(stored.Find(null));
        Assert.Equal(Lab, stored.Find("lab"));
    }

    [Fact]
    public void With_replaces_in_place_or_adds_last_and_Without_removes()
    {
        var renamed = Build with { Name = "Builder", KnownBuild = "0.10.0+abc1234" };
        var stored = StoredMachines.None.With(Build).With(Lab).With(renamed);

        Assert.Equal([renamed, Lab], stored.Items);
        Assert.Equal([Lab], stored.Without("build-server").Items);
        Assert.True(StoredMachines.None.IsEmpty);
    }

    [Fact]
    public void Stored_machines_compare_by_value()
    {
        Assert.Equal(new StoredMachines([Build, Lab]), StoredMachines.None.With(Build).With(Lab));
        Assert.NotEqual(new StoredMachines([Build, Lab]), new StoredMachines([Lab, Build]));
    }

    [Fact]
    public void The_settings_start_without_servers_or_mappings()
    {
        var config = AppConfig.Defaults("/home/user");

        Assert.True(config.Machines.IsEmpty);
        Assert.True(config.FolderMappings.IsEmpty);
        Assert.Equal(config, config with { Machines = new StoredMachines([]) });
        Assert.NotEqual(config, config with { Machines = StoredMachines.None.With(Build) });
    }
}
