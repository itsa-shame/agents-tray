using AgentsToolkit.Core.Services.ServerSetup.Records;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class InstallRecordTests
{
    private const string Owner = "0123456789abcdef0123456789abcdef";
    private const string Other = "fedcba9876543210fedcba9876543210";
    private const string Build = "0.10.0+1111111";

    [Fact]
    public void A_record_as_the_scripts_write_it_reads_back()
    {
        var record = InstallRecord.Parse(string.Join('\n', ProbeFactsTests.Record(Owner, Build, "installed")));

        Assert.NotNull(record);
        Assert.Equal((Owner, Build, "installed", true, false),
            (record.Owner, record.Build, record.State, record.UserCreated, record.LingerSet));
        Assert.Equal(["tmux", "git"], record.PackagesAdded);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"owner\": \"short\", \"packagesAdded\": []}")]
    [InlineData("{\"owner\": \"0123456789abcdef0123456789abcdef\"}")]
    [InlineData("{\"owner\": \"0123456789abcdef0123456789abcdef\", \"packagesAdded\": [\"; rm -rf /\"]}")]
    [InlineData("{\"owner\": \"0123456789abcdef0123456789abcdef\", \"packagesAdded\": [1]}")]
    public void A_record_that_does_not_read_as_one_of_the_scripts_is_none(string json)
    {
        Assert.Null(InstallRecord.Parse(json));
    }

    [Theory]
    [InlineData(Owner, Build, "installed", ExistingInstallKind.Current)]
    [InlineData(Owner, "0.9.0+2222222", "installed", ExistingInstallKind.Older)]
    [InlineData(Owner, "0.10.0+2222222", "installed", ExistingInstallKind.Older)]
    [InlineData(Owner, "0.11.0+2222222", "installed", ExistingInstallKind.Newer)]
    [InlineData(Owner, "", "installing", ExistingInstallKind.Incomplete)]
    [InlineData(Owner, Build, "installing", ExistingInstallKind.Incomplete)]
    [InlineData(Owner, "", "cleaned", ExistingInstallKind.Incomplete)]
    [InlineData(Owner, "garbage", "installed", ExistingInstallKind.Older)]
    [InlineData(Other, Build, "installed", ExistingInstallKind.Foreign)]
    public void A_record_is_this_install_s_of_its_build_or_not(string owner, string build, string state,
        ExistingInstallKind kind)
    {
        var record = new InstallRecord(owner, build, state, ["tmux"], true, false);

        Assert.Equal(kind, ExistingInstalls.Of(record, Owner, Build).Kind);
    }

    [Fact]
    public void A_record_that_does_not_read_is_a_broken_install()
    {
        Assert.Equal(ExistingInstallKind.Broken, ExistingInstalls.Of(null, Owner, Build).Kind);
    }
}
