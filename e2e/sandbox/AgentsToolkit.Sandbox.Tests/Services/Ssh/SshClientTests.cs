using System.Text.Json.Nodes;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.HostKeys;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.Ssh;

/// <summary>The ssh stand-in driven by the tray's own command lines (Core's SshCommandLine, HostKeyScanner, RootWrapper).</summary>
public class SshClientTests
{
    private const string Address = "203.0.113.10";

    [Fact]
    public async Task An_address_no_fake_server_has_does_not_resolve()
    {
        using var fixture = new FakeServerFixture();

        var result = await fixture.SshAsync(["-T", "-o", "BatchMode=yes", "203.0.113.99", "--", "true"]);

        Assert.Equal(255, result.Code);
        Assert.Equal(SshFailureKind.Unreachable, SshFailures.Classify(result.Code, result.Errors).Kind);
    }

    [Fact]
    public void The_host_key_scan_reads_the_servers_key_and_its_fingerprint()
    {
        using var fixture = new FakeServerFixture();
        var scanner = new HostKeyScanner(new InProcessSsh(fixture), () => "ssh", Path.Combine(fixture.Home, "scan"), Host.Current);

        var scan = scanner.Scan(Address, 22);

        var key = Assert.Single(scan.Keys);
        Assert.Equal(ScenarioHostKey.Default.Type, key.Type);
        Assert.Equal(HostKeyLines.KeyOf(key.Type, ScenarioHostKey.Default.Base64)!.Fingerprint, key.Fingerprint);
    }

    [Theory]
    [InlineData("unreachable", SshFailureKind.Unreachable)]
    [InlineData("refused", SshFailureKind.Unreachable)]
    public void A_server_that_cannot_be_reached_gives_no_key(string connection, SshFailureKind kind)
    {
        using var fixture = new FakeServerFixture(new JsonObject { ["connection"] = connection });
        var scanner = new HostKeyScanner(new InProcessSsh(fixture), () => "ssh", Path.Combine(fixture.Home, "scan"), Host.Current);

        var scan = scanner.Scan(Address, 22);

        Assert.Empty(scan.Keys);
        Assert.Equal(kind, scan.ProblemKind);
    }

    [Fact]
    public async Task An_unknown_host_key_is_refused_under_strict_checking_and_a_changed_one_too()
    {
        using var fixture = new FakeServerFixture(Login("admin", "s3cret"));
        var knownHosts = Path.Combine(fixture.Home, "known_hosts");
        var command = RootWrapperProbe(knownHosts, out var payload);

        var unknown = await fixture.SshAsync(command, payload);
        File.WriteAllText(knownHosts, $"{Address} ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAICIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIi\n");
        var changed = await fixture.SshAsync(command, payload);

        Assert.Equal(SshFailureKind.HostKeyUnknown, SshFailures.Classify(unknown.Code, unknown.Errors).Kind);
        Assert.Equal(SshFailureKind.HostKeyChanged, SshFailures.Classify(changed.Code, changed.Errors).Kind);
    }

    [Fact]
    public async Task A_password_login_through_askpass_runs_the_probe_and_a_wrong_one_is_refused()
    {
        using var fixture = new FakeServerFixture(Login("admin", "s3cret"));
        var knownHosts = Trusted(fixture);
        var command = RootWrapperProbe(knownHosts, out var payload);

        fixture.Password = "wrong";
        var refused = await fixture.SshAsync(command, payload);
        fixture.Password = "s3cret";
        var probe = await fixture.SshAsync(command, payload);

        Assert.Equal(SshFailureKind.AuthenticationFailed, SshFailures.Classify(refused.Code, refused.Errors).Kind);
        Assert.Equal(0, probe.Code);
        var facts = StepOutput.Of(probe.Lines).Facts();
        Assert.Equal("ubuntu", facts["os-id"]);
        Assert.Equal("x86_64", facts["machine"]);
        Assert.Equal("no", facts["record"]);
        Assert.Equal("agents-toolkit-exit:0", probe.Lines[^1]);
    }

    [Fact]
    public async Task An_expired_password_ends_the_login_as_openssh_does_without_a_terminal()
    {
        var scenario = Login("admin", "s3cret");
        ((JsonObject)scenario["logins"]![0]!)["passwordExpired"] = true;
        using var fixture = new FakeServerFixture(scenario) { Password = "s3cret" };
        var command = RootWrapperProbe(Trusted(fixture), out var payload);

        var result = await fixture.SshAsync(command, payload);

        var failure = StepFailures.Connection(SshRun.Of(result.Code, result.Lines, result.Errors, false, false), SetupStep.Probe);
        Assert.Equal(SetupFailureReason.PasswordExpired, failure.Reason);
    }

    [Theory]
    [InlineData("sudoPassword", "s3cret", null, "sudo-password")]
    [InlineData("sudoNoPassword", "s3cret", null, "sudo-nopasswd")]
    [InlineData("root", "s3cret", null, "root")]
    [InlineData("sudoPassword", "nope", SetupFailureReason.WrongPassword, "sudo-password")]
    [InlineData("notAllowed", "s3cret", SetupFailureReason.NotAllowed, "sudo-password")]
    [InlineData("noSudo", "s3cret", SetupFailureReason.SudoMissing, null)]
    public async Task The_root_check_elevates_as_the_login_allows(string access, string sudoPassword,
        SetupFailureReason? refused, string? elevation)
    {
        var scenario = Login("admin", "s3cret");
        ((JsonObject)scenario["logins"]![0]!)["access"] = access;
        using var fixture = new FakeServerFixture(scenario) { Password = "s3cret" };
        var bytes = RootWrapper.Bytes(StepScripts.Step(StepScripts.RootCheck));
        var command = PasswordCommand(Trusted(fixture), RootWrapper.Command(bytes, true));

        var result = await fixture.SshAsync(command, RootWrapper.Payload(sudoPassword, bytes));

        var run = SshRun.Of(result.Code, result.Lines, result.Errors, false, false);
        var output = StepOutput.Of(run.Lines);
        Assert.Equal(refused, StepFailures.Elevation(run, output, SetupStep.Probe)?.Reason);
        Assert.Equal(elevation, output.First(StepOutput.Elevation));
        if (refused is null) Assert.Equal("0", output.Facts()["uid"]);
    }

    /// <summary>The probe through the wrapper as the setup login, as ProbeFlow sends it.</summary>
    internal static string[] RootWrapperProbe(string knownHosts, out byte[] payload)
    {
        var bytes = RootWrapper.Bytes(StepScripts.Step(StepScripts.Probe));
        payload = RootWrapper.Payload(null, bytes);
        return PasswordCommand(knownHosts, RootWrapper.Command(bytes, false));
    }

    internal static string[] PasswordCommand(string knownHosts, RemoteCommand command)
    {
        var spec = SshCommandLine.WithPassword("ssh", "none", new SshLogin(Address, 22, "admin"), [knownHosts], command,
            ProcessStartSpec.NoEnvironment);
        return [.. spec.Arguments];
    }

    /// <summary>The server's key in a known-hosts file, as a confirmed host key is kept.</summary>
    internal static string Trusted(FakeServerFixture fixture)
    {
        var file = Path.Combine(fixture.Home, "known_hosts");
        KnownHostsFile.Add(file, Address, 22, HostKeyLines.KeyOf(ScenarioHostKey.Default.Type, ScenarioHostKey.Default.Base64)!);
        return file;
    }

    internal static JsonObject Login(string user, string password)
    {
        return new JsonObject { ["logins"] = new JsonArray(new JsonObject { ["user"] = user, ["password"] = password }) };
    }
}
