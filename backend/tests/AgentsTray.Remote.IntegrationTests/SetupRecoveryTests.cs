using AgentsTray.Cli.Tests;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Machines;
using Xunit.Abstractions;

namespace AgentsTray.Remote.IntegrationTests;

/// <summary>
///     What a setup survives and what it leaves to a clean (docs/remote-agents/PLAN.md, R3): an apt run whose ssh is
///     killed is picked up again; another tray install's server part is offered for a clean only, and cleaned through a
///     setup login; sudo-rs takes the password and the helper's rule as classic sudo does. Each ends with the server as it
///     was before.
/// </summary>
[Trait("Needs", "Docker")]
[Collection(ServerCollection.Name)]
public sealed class SetupRecoveryTests(ServerPackage package, ITestOutputHelper output)
{
    /// <summary>The variable that lets the vendors' installers run (about 1.1 GB of downloads): 1 to run them.</summary>
    public const string AgentsVariable = "AGENTS_TRAY_TEST_AGENTS";

    [Fact]
    public async Task An_apt_run_whose_ssh_is_killed_is_picked_up_again()
    {
        await using var scene = await SceneAsync("debian:13-slim", SudoKind.Classic);
        var probe = await scene.Driver.ProbeOkAsync(SetupServer.Admin);

        var running = scene.Driver.SetUpAsync(probe.Session!, "Cut server");
        Assert.True(await WaitAsync(() => scene.Backend.Progress.Any(item =>
            item is { Step: SetupStep.Packages, Output: not null })), "apt never printed anything");
        // The setup login's ssh session on the server ends; the job it started runs on, detached.
        await scene.Server.RunAsync(
            "for p in /proc/[0-9]*; do tr '\\0' ' ' < $p/cmdline 2>/dev/null | grep -qE '^sshd(-session)?: admin' && kill -9 ${p#/proc/}; done; true");
        var outcome = await running;

        Assert.True(outcome.Failure is null, $"the setup failed: {outcome.Failure}");
        // The packages ran as one job to its end: the second ssh followed it rather than starting another.
        Assert.Equal("done 0", (await scene.Server.RunAsync("cat /run/agents-tray-remote/jobs/packages.status")).Trim());
        await scene.CleanAndCompareAsync(outcome.Machine!.Id);
    }

    [Fact]
    public async Task Another_install_s_server_part_is_offered_for_a_clean_and_cleaned_through_a_setup_login()
    {
        await using var scene = await SceneAsync("ubuntu:24.04", SudoKind.Classic);
        var probe = await scene.Driver.ProbeOkAsync(SetupServer.Admin);
        var setUp = await scene.Driver.SetUpAsync(probe.Session!, "Shared server");
        Assert.Null(setUp.Failure);
        await scene.Server.RunAsync(
            "sed -i 's/^  \"owner\": \".*\",$/  \"owner\": \"fedcba9876543210fedcba9876543210\",/' /var/lib/agents-tray-remote/install.json");

        var foreign = await scene.Driver.ProbeAsync(SetupServer.Admin);
        Assert.Equal(SetupFailureReason.ForeignInstall, foreign.Failure?.Reason);
        Assert.Equal(ExistingInstallKind.Foreign, foreign.Existing?.Kind);
        Assert.NotNull(foreign.Session);
        Assert.Equal(SetupFailureReason.ForeignInstall, (await scene.Driver.UpdateAsync(setUp.Machine!.Id)).Failure?.Reason);

        var cleaned = await scene.Driver.CleanAsync(null, foreign.Session, CleanData.Everything);
        Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
        await scene.CompareAsync();
    }

    [Fact]
    public async Task Sudo_rs_takes_the_password_and_the_helper_s_rule()
    {
        await using var scene = await SceneAsync("ubuntu:26.04", SudoKind.Rs);
        var probe = await scene.Driver.ProbeOkAsync(SetupServer.Admin);
        Assert.Equal(RootAccess.SudoPassword, probe.RootAccess);

        var setUp = await scene.Driver.SetUpAsync(probe.Session!, "Rust sudo");
        Assert.True(setUp.Failure is null, $"the setup failed: {setUp.Failure}");
        Assert.Null((await scene.Driver.UpdateAsync(setUp.Machine!.Id)).Failure);
        await scene.CleanAndCompareAsync(setUp.Machine.Id);
    }

    [Fact]
    [Trait("Needs", "Internet")]
    public async Task The_three_agents_are_installed_by_their_vendors_installers_and_cleaned_away()
    {
        if (Environment.GetEnvironmentVariable(AgentsVariable) != "1") return;

        await using var scene = await SceneAsync("ubuntu:24.04", SudoKind.Classic);
        var probe = await scene.Driver.ProbeOkAsync(SetupServer.Admin);
        var setUp = await scene.Driver.SetUpAsync(probe.Session!, "Agents server", AgentKind.Claude, AgentKind.Codex,
            AgentKind.Antigravity);

        Assert.True(setUp.Failure is null, $"the setup failed: {setUp.Failure}");
        foreach (var command in new[] { "claude", "codex", "agy" })
            Assert.True(await scene.Server.HoldsAsync($"test -x /home/agents-tray/.local/bin/{command}"), command);
        await scene.CleanAndCompareAsync(setUp.Machine!.Id);
    }

    private async Task<Scene> SceneAsync(string image, SudoKind sudo)
    {
        var local = new TempDir();
        var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        var server = await SetupServer.StartAsync(image, password, sudo, key.PublicKey);
        var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        var scene = new Scene(local, loggers, server, backend, driver, await ServerSnapshot.TakeAsync(server), output);
        await driver.TrustHostKeyAsync();
        return scene;
    }

    private static async Task<bool> WaitAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromMinutes(5);
        while (DateTime.UtcNow < deadline && !condition()) await Task.Delay(200);
        return condition();
    }

    /// <summary>One test's server, backend and first snapshot, disposed together.</summary>
    private sealed record Scene(
        TempDir Local,
        IDisposable Loggers,
        SetupServer Server,
        TestBackend Backend,
        SetupDriver Driver,
        ServerSnapshot First,
        ITestOutputHelper Output) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Backend.DisposeAsync();
            await Server.DisposeAsync();
            Loggers.Dispose();
            Local.Dispose();
        }

        /// <summary>A full clean through the stored server's helper, then the server compared with its first state.</summary>
        public async Task CleanAndCompareAsync(string machineId)
        {
            var cleaned = await Driver.CleanAsync(machineId, null, CleanData.Everything);
            Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
            await CompareAsync();
        }

        public async Task CompareAsync()
        {
            Assert.True(await Server.JobsEndedAsync(), "the helper's job did not end");
            var last = await ServerSnapshot.TakeAsync(Server);
            Output.WriteLine("versions apt raised: " + string.Join(", ", last.VersionsAgainst(First)));
            var difference = last.Against(First);
            Assert.True(difference.Count == 0, "the server differs from its first state:\n" + string.Join("\n", difference));
            Assert.True(await ServerSnapshot.BackupsNameNoServiceUser(Server));
        }
    }
}
