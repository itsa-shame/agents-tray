using AgentsToolkit.Core.Services.ServerSetup.Probe;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class ProbeFactsTests
{
    private const string Owner = "0123456789abcdef0123456789abcdef";
    private const string Build = "0.10.0+1111111";

    [Fact]
    public void The_probe_s_facts_read_into_what_the_form_shows()
    {
        var probe = ProbeFacts.Read(StepOutput.Of(SetupFixture.Facts()), Owner, Build);

        Assert.Equal("debian", probe.OsId);
        Assert.Equal("12", probe.OsVersion);
        Assert.Equal("Debian GNU/Linux 12 (bookworm)", probe.OsName);
        Assert.Equal("x86_64", probe.Cpu);
        Assert.Equal(ServerArchitecture.X64, probe.Architecture);
        Assert.Equal("2.36", probe.Glibc);
        Assert.Equal(10240, probe.FreeMegabytes);
        Assert.False(probe.Systemd);
        Assert.Equal(["tmux", "git"], probe.MissingPackages);
        Assert.Null(probe.Existing);
        Assert.Null(probe.Session);
    }

    [Theory]
    [InlineData("x86_64", ServerArchitecture.X64)]
    [InlineData("aarch64", ServerArchitecture.Arm64)]
    [InlineData("armv7l", null)]
    [InlineData("riscv64", null)]
    public void The_architecture_is_one_the_server_part_is_built_for(string cpu, ServerArchitecture? architecture)
    {
        Assert.Equal(architecture, ProbeFacts.ArchitectureOf(cpu));
    }

    [Fact]
    public void An_install_record_of_this_install_and_build_is_current()
    {
        var output = StepOutput.Of(SetupFixture.Facts("yes", Record(Owner, Build, "installed")));

        var existing = ProbeFacts.Read(output, Owner, Build).Existing;

        Assert.Equal(ExistingInstallKind.Current, existing?.Kind);
        Assert.Equal(Build, existing?.Build);
        Assert.True(existing?.UserCreated);
        Assert.Equal(["tmux", "git"], existing?.PackagesAdded);
    }

    [Fact]
    public void A_record_the_login_cannot_read_is_broken()
    {
        var existing = ProbeFacts.Read(StepOutput.Of(SetupFixture.Facts("unreadable")), Owner, Build).Existing;

        Assert.Equal(ExistingInstallKind.Broken, existing?.Kind);
    }

    /// <summary>A record as lib.sh's at_record_save writes it, line by line.</summary>
    internal static string[] Record(string owner, string build, string state)
    {
        return
        [
            "{", "  \"version\": 1,", $"  \"owner\": \"{owner}\",", $"  \"build\": \"{build}\",",
            $"  \"state\": \"{state}\",", "  \"packagesAdded\": [\"tmux\", \"git\"],", "  \"userCreated\": true,",
            "  \"lingerSet\": false,", "  \"updatedAt\": \"2026-12-10T12:00:00Z\"", "}"
        ];
    }
}
