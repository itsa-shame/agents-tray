using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Tests.Config.Machines;

public class MachineIdsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("local")]
    public void No_id_and_the_well_known_one_name_this_computer(string? id)
    {
        Assert.True(MachineIds.IsLocal(id));
        Assert.False(MachineIds.IsServerId(id));
    }

    [Theory]
    [InlineData("build-server", true)]
    [InlineData("server-2", true)]
    [InlineData("9lives", true)]
    [InlineData("Build", false)]
    [InlineData("-server", false)]
    [InlineData("server one", false)]
    [InlineData("", false)]
    [InlineData("a1234567890123456789012345678901234567890", false)]
    public void A_server_id_is_a_short_lower_case_slug(string id, bool valid)
    {
        Assert.Equal(valid, MachineIds.IsServerId(id));
        Assert.False(MachineIds.IsLocal(id));
    }

    [Fact]
    public void A_new_id_comes_from_the_name_and_is_never_taken_or_this_computer_s()
    {
        Assert.Equal("build-server", MachineIds.For("Build server", []));
        Assert.Equal("build-server-2", MachineIds.For("Build server", ["build-server"]));
        Assert.Equal("local-2", MachineIds.For("Local", []));
        Assert.Equal("server", MachineIds.For("…", []));
        Assert.True(MachineIds.IsServerId(MachineIds.For(new string('x', 80), [])));
    }
}
