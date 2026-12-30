using AgentsToolkit.Core.Services.ServerSetup.Probe;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class ServerSupportTests
{
    private static readonly MachineProbe Fine = new()
    {
        OsId = "debian", OsVersion = "12", Cpu = "x86_64", Architecture = ServerArchitecture.X64, Glibc = "2.36",
        FreeMegabytes = 20_000
    };

    [Theory]
    [InlineData("debian", "12", true)]
    [InlineData("debian", "13", true)]
    [InlineData("debian", "11", false)]
    [InlineData("ubuntu", "22.04", true)]
    [InlineData("ubuntu", "24.04", true)]
    [InlineData("ubuntu", "26.04", true)]
    [InlineData("ubuntu", "20.04", false)]
    [InlineData("ubuntu", "21.10", false)]
    [InlineData("fedora", "41", false)]
    [InlineData("debian", null, false)]
    [InlineData("debian", "trixie", false)]
    public void Debian_12_and_Ubuntu_22_04_onwards_are_set_up(string id, string? version, bool supported)
    {
        Assert.Equal(supported, ServerSupport.IsSupportedOs(id, version));
    }

    [Fact]
    public void A_server_that_meets_every_rule_is_set_up()
    {
        Assert.Null(ServerSupport.Refusal(Fine, false));
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public void A_server_that_misses_a_rule_is_refused_with_that_rule(MachineProbe probe, SetupFailureReason reason)
    {
        var refusal = ServerSupport.Refusal(probe, false);

        Assert.Equal(reason, refusal?.Reason);
        Assert.Equal(SetupStep.Probe, refusal?.Step);
    }

    public static TheoryData<MachineProbe, SetupFailureReason> Refused()
    {
        return new TheoryData<MachineProbe, SetupFailureReason>
        {
            { Fine with { OsVersion = "11" }, SetupFailureReason.UnsupportedOs },
            { Fine with { Cpu = "armv7l", Architecture = null }, SetupFailureReason.UnsupportedArchitecture },
            { Fine with { Glibc = "2.31" }, SetupFailureReason.OldGlibc },
            { Fine with { Glibc = null }, SetupFailureReason.OldGlibc },
            { Fine with { FreeMegabytes = 1024 }, SetupFailureReason.LowSpace },
            { Fine with { Existing = new ExistingInstall(ExistingInstallKind.Foreign) }, SetupFailureReason.ForeignInstall },
            { Fine with { Existing = new ExistingInstall(ExistingInstallKind.Broken) }, SetupFailureReason.BrokenInstall },
            { Fine with { Existing = new ExistingInstall(ExistingInstallKind.Newer) }, SetupFailureReason.NewerInstall }
        };
    }

    [Fact]
    public void An_account_named_like_the_service_user_that_no_record_explains_is_refused()
    {
        Assert.Equal(SetupFailureReason.ServiceUserTaken, ServerSupport.Refusal(Fine, true)?.Reason);
    }

    [Theory]
    [InlineData(ExistingInstallKind.Current)]
    [InlineData(ExistingInstallKind.Older)]
    [InlineData(ExistingInstallKind.Incomplete)]
    public void This_install_s_server_part_is_set_up_again_in_place(ExistingInstallKind kind)
    {
        Assert.Null(ServerSupport.Refusal(Fine with { Existing = new ExistingInstall(kind) }, false));
    }
}
