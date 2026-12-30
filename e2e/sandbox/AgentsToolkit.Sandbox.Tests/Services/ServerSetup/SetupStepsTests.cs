using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Flows;
using AgentsToolkit.Core.Services.ServerSetup.Probe;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Sandbox.Emulators.Tools;
using AgentsToolkit.Sandbox.Services.ServerSetup;
using AgentsToolkit.Sandbox.Tests.Services.Ssh;
using StepScripts = AgentsToolkit.Core.Services.ServerSetup.Steps.StepScripts;

namespace AgentsToolkit.Sandbox.Tests.Services.ServerSetup;

/// <summary>A setup's steps on a fake server, sent as the tray composes them and read back by the tray's own readers.</summary>
public class SetupStepsTests
{
    private const string Address = "203.0.113.10";
    private const string Build = "0.10.0+abcdef0";

    [Fact]
    public async Task A_whole_setup_leaves_the_record_the_user_the_part_and_the_build()
    {
        using var fixture = new FakeServerFixture(SshClientTests.Login("admin", "s3cret")) { Password = "s3cret" };
        var knownHosts = SshClientTests.Trusted(fixture);
        var key = MakeKey(fixture);

        await RootAsync(fixture, knownHosts, StepScripts.Step(StepScripts.Prepare, StepParameter.Owner(FakeServerFixture.Owner)));
        await RootAsync(fixture, knownHosts, StepScripts.Step(StepScripts.Packages, StepParameter.JobToken(SharedSteps.NewToken())));
        await RootAsync(fixture, knownHosts, StepScripts.Step(StepScripts.ServiceUser, StepParameter.Owner(FakeServerFixture.Owner),
            StepParameter.Key(File.ReadAllText(key + ".pub").Trim())));
        var linger = await RootAsync(fixture, knownHosts, StepScripts.Step(StepScripts.Linger, StepParameter.Owner(FakeServerFixture.Owner)));
        await RootAsync(fixture, knownHosts, StepScripts.InstallHelperStep(FakeServerFixture.Owner));
        var upload = await UploadAsync(fixture, knownHosts, key);
        var record = await ServiceAsync(fixture, knownHosts, key,
            RemoteCommand.Reporting("sudo", "-n", ServerNames.Current.HelperPath, "update", SharedSteps.NewToken()), null);
        var look = await ServiceAsync(fixture, knownHosts, key, null, StepScripts.Step(StepScripts.Probe));

        Assert.True(linger.Has(StepOutput.Result, "unavailable"));
        Assert.Equal(0, upload.ExitCode);
        Assert.Equal(Build, StepOutput.Of(record.Lines).First(StepOutput.Build));
        var probe = ProbeFacts.Read(StepOutput.Of(look.Lines), FakeServerFixture.Owner, Build);
        Assert.Equal(ExistingInstallKind.Current, probe.Existing?.Kind);
        Assert.Empty(probe.MissingPackages);
        Assert.True(Directory.Exists(Path.Combine(ServerPart.Root(fixture.Server), "current")));
    }

    [Fact]
    public async Task A_step_cut_by_the_scenario_reports_nothing_and_its_retry_follows_the_job()
    {
        var scenario = SshClientTests.Login("admin", "s3cret");
        scenario["steps"] = new JsonObject { ["packages"] = new JsonObject { ["cutTimes"] = 1 } };
        using var fixture = new FakeServerFixture(scenario) { Password = "s3cret" };
        var knownHosts = SshClientTests.Trusted(fixture);
        await RootAsync(fixture, knownHosts, StepScripts.Step(StepScripts.Prepare, StepParameter.Owner(FakeServerFixture.Owner)));
        var packages = StepScripts.Step(StepScripts.Packages, StepParameter.JobToken(SharedSteps.NewToken()));

        var cut = await RawRootAsync(fixture, knownHosts, packages);
        var again = await RawRootAsync(fixture, knownHosts, packages);

        Assert.False(cut.ExitReported);
        Assert.False(StepFailures.IsFinal(StepFailures.Connection(cut, SetupStep.Packages)));
        Assert.True(again.ExitReported);
        Assert.Equal(0, again.ExitCode);
        Assert.True(StepOutput.Of(again.Lines).Has(StepOutput.Job, "following"));
    }

    [Fact]
    public async Task A_step_the_scenario_fails_is_refused_with_its_reason()
    {
        var scenario = SshClientTests.Login("admin", "s3cret");
        scenario["steps"] = new JsonObject { ["prepare"] = new JsonObject { ["failExit"] = 70, ["failRefused"] = "foreign" } };
        using var fixture = new FakeServerFixture(scenario) { Password = "s3cret" };

        var run = await RawRootAsync(fixture, SshClientTests.Trusted(fixture),
            StepScripts.Step(StepScripts.Prepare, StepParameter.Owner(FakeServerFixture.Owner)));

        Assert.Equal(SetupFailureReason.ForeignInstall, StepFailures.Script(run, StepOutput.Of(run.Lines), SetupStep.Prepare).Reason);
    }

    [Fact]
    public async Task Another_installs_record_is_refused_by_prepare_and_the_probe_names_it_foreign()
    {
        var scenario = SshClientTests.Login("admin", "s3cret");
        scenario["existing"] = new JsonObject { ["owner"] = "1234567890abcdef1234567890abcdef", ["build"] = Build };
        using var fixture = new FakeServerFixture(scenario) { Password = "s3cret" };
        var knownHosts = SshClientTests.Trusted(fixture);

        var probe = await fixture.SshAsync(SshClientTests.RootWrapperProbe(knownHosts, out var payload), payload);
        var prepare = await RawRootAsync(fixture, knownHosts, StepScripts.Step(StepScripts.Prepare, StepParameter.Owner(FakeServerFixture.Owner)));

        Assert.Equal(ExistingInstallKind.Foreign, ProbeFacts.Read(StepOutput.Of(probe.Lines), FakeServerFixture.Owner, Build).Existing?.Kind);
        Assert.Equal(SetupFailureReason.ForeignInstall, StepFailures.Script(prepare, StepOutput.Of(prepare.Lines), SetupStep.Prepare).Reason);
    }

    private static async Task<StepOutput> RootAsync(FakeServerFixture fixture, string knownHosts, string script)
    {
        var run = await RawRootAsync(fixture, knownHosts, script);
        Assert.True(run.ExitReported, string.Join('\n', run.Lines) + run.Errors);
        Assert.Equal(0, run.ExitCode);
        return StepOutput.Of(run.Lines);
    }

    private static async Task<SshRun> RawRootAsync(FakeServerFixture fixture, string knownHosts, string script)
    {
        var bytes = RootWrapper.Bytes(script);
        var result = await fixture.SshAsync(SshClientTests.PasswordCommand(knownHosts, RootWrapper.Command(bytes, true)),
            RootWrapper.Payload("s3cret", bytes));
        return SshRun.Of(result.Code, result.Lines, result.Errors, false, false);
    }

    /// <summary>A command (or a user-mode step script) as the service user with the key, as the tray's key logins send it.</summary>
    private static async Task<SshRun> ServiceAsync(FakeServerFixture fixture, string knownHosts, string key, RemoteCommand? command,
        string? script)
    {
        var bytes = script is null ? null : RootWrapper.Bytes(script);
        var spec = SshCommandLine.WithKey("ssh", "none", new SshLogin(Address, 22, ServerNames.Current.User), key, [knownHosts],
            command ?? RootWrapper.Command(bytes!, false));
        var result = await fixture.SshAsync([.. spec.Arguments], bytes is null ? null : RootWrapper.Payload(null, bytes));
        return SshRun.Of(result.Code, result.Lines, result.Errors, false, false);
    }

    private static async Task<SshRun> UploadAsync(FakeServerFixture fixture, string knownHosts, string key)
    {
        var folder = "agents-toolkit-server-0.10.0-linux-x64";
        var archive = Archive(folder);
        var command = UploadCommand.For(archive.Length, Convert.ToHexStringLower(SHA256.HashData(archive)), Build, folder);
        var spec = SshCommandLine.WithKey("ssh", "none", new SshLogin(Address, 22, ServerNames.Current.User), key, [knownHosts], command);
        var result = await fixture.SshAsync([.. spec.Arguments], archive);
        return SshRun.Of(result.Code, result.Lines, result.Errors, false, false);
    }

    private static byte[] Archive(string folder)
    {
        var bytes = new MemoryStream();
        using (var gzip = new GZipStream(bytes, CompressionLevel.Fastest, true))
        using (var tar = new TarWriter(gzip))
        {
            foreach (var name in new[] { "agents-toolkit-cli", "agents-toolkit-server" })
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, $"{folder}/{name}") { DataStream = new MemoryStream([1, 2, 3]) });
        }

        return bytes.ToArray();
    }

    private static string MakeKey(FakeServerFixture fixture)
    {
        var key = Path.Combine(fixture.Home, ".ssh", "id_test");
        Directory.CreateDirectory(Path.GetDirectoryName(key)!);
        File.WriteAllText(key, "made-up");
        File.WriteAllText(key + ".pub", SshKeygenEmulator.PublicLine(new byte[32], "test") + "\n");
        return key;
    }
}
