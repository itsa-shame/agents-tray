using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage R3's done-when (docs/remote-agents/PLAN.md): a fresh Debian or Ubuntu set up from address + login + password,
///     updated and cleaned back to its first state, all through the backend's API. On the way: the decision-20 data of a
///     server set up already and a second setup in place (with the agents' sudo, decision 24), an update from an
///     older-looking build, a partial clean that keeps exactly what was left unticked, and a full clean through a setup
///     login afterwards.
/// </summary>
[Trait("Needs", "Docker")]
public sealed class SetupFlowTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private const string Home = "/home/agents-toolkit";

    private const string AsService = "runuser -u agents-toolkit -- ";

    private const string Helper = "/usr/local/lib/agents-toolkit-remote/agents-toolkit-remote";

    [Theory]
    [InlineData("debian:12-slim")]
    [InlineData("debian:13-slim")]
    [InlineData("ubuntu:22.04")]
    [InlineData("ubuntu:24.04")]
    [InlineData("ubuntu:26.04")]
    public async Task A_fresh_server_is_set_up_updated_and_cleaned_back_to_its_first_state(string image)
    {
        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync(image, password, SudoKind.Classic, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        var first = await ServerSnapshot.TakeAsync(server);

        await driver.TrustHostKeyAsync();
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        Assert.Equal(RootAccess.SudoPassword, probe.RootAccess);
        Assert.Equal(ServerArchitecture.X64, probe.Architecture);
        Assert.Contains("tmux", probe.MissingPackages);
        Assert.Null(probe.Existing);

        var setUp = await driver.SetUpAsync(probe.Session!, "Test server");
        var machine = Assert.IsType<Domain.Config.Machines.Machine>(setUp.Machine);
        Assert.Equal(BackendBuild.Current, machine.KnownBuild);
        Assert.Equal(
            [SetupStep.Prepare, SetupStep.Packages, SetupStep.ServiceUser, SetupStep.Helper, SetupStep.Upload,
                SetupStep.Record, SetupStep.Verify],
            backend.StepsOf(driver.LastRun, StepState.Done));
        Assert.Equal([SetupStep.Linger], backend.StepsOf(driver.LastRun, StepState.Unavailable));
        Assert.Contains(await backend.Client.Machines.ListAsync(), item => item.Id == machine.Id);
        Assert.DoesNotContain(password, string.Join("\n", backend.Progress.Select(item => item.Output)));
        Assert.False(await server.HoldsAsync(AsService + "sudo -n true"), "the agents got sudo without asking for it");

        await SetUpAgainAsync(driver, server, machine);
        await UpdateFromAnOlderBuildAsync(driver, server, machine);
        await KeepWhatWasLeftUntickedAsync(driver, server, backend, machine, first);
        await CleanTheRestAsync(driver, server, first);
    }

    /// <summary>
    ///     A set-up server seen again by Add machine: this install's, current; a setup again repairs it in place, this time
    ///     with the agents' sudo; the helper's packages takes a name (one installed already: the server stays as it was)
    ///     and refuses an option.
    /// </summary>
    private static async Task SetUpAgainAsync(SetupDriver driver, SetupServer server,
        Domain.Config.Machines.Machine machine)
    {
        var again = await driver.ProbeOkAsync(SetupServer.Admin);
        Assert.Equal(ExistingInstallKind.Current, again.Existing?.Kind);
        Assert.True(again.Existing!.UserCreated);
        Assert.Contains("tmux", again.Existing.PackagesAdded);
        Assert.Empty(again.MissingPackages);

        var repaired = await driver.SetUpAsync(again.Session!, "Test server", true);
        Assert.Null(repaired.Failure);
        Assert.Equal(machine.Id, repaired.Machine!.Id);
        Assert.True(await server.HoldsAsync(AsService + "sudo -n true"), "the agents' sudo asks for a password");
        Assert.Contains("installed: tmux", await server.RunAsync(AsService + $"sudo -n {Helper} packages tmux"));
        Assert.False(await server.HoldsAsync(AsService + $"sudo -n {Helper} packages -oDebug::x=1"));
    }

    /// <summary>The server part made to look older (build folder, link and record), then updated with the key alone.</summary>
    private static async Task UpdateFromAnOlderBuildAsync(SetupDriver driver, SetupServer server,
        Domain.Config.Machines.Machine machine)
    {
        await server.RunAsync(
            $"cd {Home}/.local/lib/agents-toolkit && b=$(readlink current) && mv \"$b\" 0.9.0+old && ln -sfn 0.9.0+old current && " +
            "sed -i 's/^  \"build\": \".*\",$/  \"build\": \"0.9.0+old\",/' /var/lib/agents-toolkit-remote/install.json");
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        Assert.Equal(ExistingInstallKind.Older, probe.Existing?.Kind);
        Assert.Equal("0.9.0+old", probe.Existing!.Build);

        var updated = await driver.UpdateAsync(machine.Id);
        Assert.Null(updated.Failure);
        Assert.Equal(BackendBuild.Current, updated.Machine!.KnownBuild);
        Assert.Equal(BackendBuild.Current, (await server.RunAsync($"readlink {Home}/.local/lib/agents-toolkit/current")).Trim());
        Assert.False(await server.HoldsAsync($"test -e {Home}/.local/lib/agents-toolkit/0.9.0+old"));
        Assert.Contains($"\"build\": \"{BackendBuild.Current}\"", await server.RunAsync("cat /var/lib/agents-toolkit-remote/install.json"));
    }

    /// <summary>
    ///     A clean with the sign-ins left unticked, through the helper with the key: the server part, the packages, the
    ///     helper and its rule go; the account stays with exactly the sign-ins, and a record that it is this install's.
    /// </summary>
    private async Task KeepWhatWasLeftUntickedAsync(SetupDriver driver, SetupServer server, TestBackend backend,
        Domain.Config.Machines.Machine machine, ServerSnapshot first)
    {
        await server.RunAsync(
            $"runuser -u agents-toolkit -- sh -c 'cd {Home} && mkdir -p .claude/projects/p projects/site .local/share/AgentsToolkit/status && " +
            "echo s > .claude/.credentials.json && echo t > .claude/projects/p/1.jsonl && echo p > projects/site/a.txt && " +
            "echo d > .local/share/AgentsToolkit/settings.db && echo r > .local/share/AgentsToolkit/status/1.json'");

        var cleaned = await driver.CleanAsync(machine.Id, null, new CleanData(false, true, true));
        Assert.Null(cleaned.Failure);
        Assert.DoesNotContain(await backend.Client.Machines.ListAsync(), item => item.Id == machine.Id);

        Assert.True(await server.JobsEndedAsync(), "the helper's job did not end");
        var left = (await ServerSnapshot.TakeAsync(server)).Against(first);
        output.WriteLine("after the partial clean:\n" + string.Join("\n", left));
        Assert.All(left, line => Assert.True(IsKeptPart(line), $"not kept on purpose: {line}"));
        Assert.Contains("\"state\": \"cleaned\"", await server.RunAsync("cat /var/lib/agents-toolkit-remote/install.json"));
        Assert.True(await server.HoldsAsync($"test -f {Home}/.claude/.credentials.json && test -f {Home}/.local/share/AgentsToolkit/settings.db"));
        Assert.False(await server.HoldsAsync($"test -e {Home}/.claude/projects || test -e {Home}/projects || test -e {Home}/.local/share/AgentsToolkit/status"));
    }

    /// <summary>
    ///     What a partial clean leaves: the account (its lines, so the account files' contents differ), its home with the
    ///     sign-ins, the record that it is this install's.
    /// </summary>
    internal static bool IsKeptPart(string line)
    {
        string[] accountFiles = ["/etc/passwd", "/etc/group", "/etc/shadow", "/etc/gshadow", "/etc/subuid", "/etc/subgid"];
        return (line.StartsWith("+ ", StringComparison.Ordinal) &&
                (line.Contains("agents-toolkit", StringComparison.Ordinal) || line.Contains(Home, StringComparison.Ordinal))) ||
               (line.Contains(" md5 ", StringComparison.Ordinal) &&
                accountFiles.Any(file => line.EndsWith("  " + file, StringComparison.Ordinal)));
    }

    /// <summary>The rest cleaned through a setup login (the helper is gone): the server is as it was before the setup.</summary>
    private async Task CleanTheRestAsync(SetupDriver driver, SetupServer server, ServerSnapshot first)
    {
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        Assert.Equal(ExistingInstallKind.Incomplete, probe.Existing?.Kind);

        var cleaned = await driver.CleanAsync(null, probe.Session, CleanData.Everything);
        Assert.Null(cleaned.Failure);
        Assert.True(await server.JobsEndedAsync(), "the helper's job did not end");

        var last = await ServerSnapshot.TakeAsync(server);
        output.WriteLine("versions apt raised: " + string.Join(", ", last.VersionsAgainst(first)));
        var difference = last.Against(first);
        Assert.True(difference.Count == 0, "the server differs from its first state:\n" + string.Join("\n", difference));
        Assert.True(await ServerSnapshot.BackupsNameNoServiceUser(server));
    }
}
