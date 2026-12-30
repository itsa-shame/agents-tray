using System.Text;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     What a setup survives and what it leaves to a clean (docs/remote-agents/PLAN.md, R3): an apt run whose ssh is
///     killed is picked up again; another tray install's server part is offered for a clean only, and cleaned through a
///     setup login; sudo-rs takes the password and the helper's rule as classic sudo does. Each ends with the server as it
///     was before.
/// </summary>
[Trait("Needs", "Docker")]
public sealed class SetupRecoveryTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    /// <summary>The variable that lets the vendors' installers run (about 1.1 GB of downloads): 1 to run them.</summary>
    public const string AgentsVariable = "AGENTS_TOOLKIT_TEST_AGENTS";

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
        Assert.Equal("done 0", (await scene.Server.RunAsync("cat /run/agents-toolkit-remote/jobs/packages.status")).Trim());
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
            "sed -i 's/^  \"owner\": \".*\",$/  \"owner\": \"fedcba9876543210fedcba9876543210\",/' /var/lib/agents-toolkit-remote/install.json");

        var foreign = await scene.Driver.ProbeAsync(SetupServer.Admin);
        Assert.Equal(SetupFailureReason.ForeignInstall, foreign.Failure?.Reason);
        Assert.Equal(ExistingInstallKind.Foreign, foreign.Existing?.Kind);
        Assert.NotNull(foreign.Session);
        Assert.Equal(SetupFailureReason.ForeignInstall, (await scene.Driver.UpdateAsync(setUp.Machine!.Id)).Failure?.Reason);

        var cleaned = await scene.Driver.CleanAsync(null, foreign.Session, CleanData.Everything);
        Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
        await scene.CompareAsync();
    }

    /// <summary>
    ///     Add machine's Clean first, then Add machine again at once: the clean's job removes its files late (20 s after its
    ///     status, so the step can read it), and a setup started meanwhile makes the root jobs' folder again for its own
    ///     jobs. Seen on a real Ubuntu: that late removal took the whole folder under the setup ("Install record": `cp:
    ///     cannot create regular file '/run/agents-toolkit-remote/jobs/update.sh'`). Now it takes only its own and older
    ///     jobs' files, under the lock a job's start takes too.
    /// </summary>
    [Fact]
    public async Task A_setup_right_after_a_clean_keeps_its_jobs_through_the_clean_s_late_tidy()
    {
        await using var scene = await SceneAsync("debian:12-slim", SudoKind.Classic);
        var probe = await scene.Driver.ProbeOkAsync(SetupServer.Admin);
        var first = await scene.Driver.SetUpAsync(probe.Session!, "First server");
        Assert.True(first.Failure is null, $"the first setup failed: {first.Failure}");

        var there = await scene.Driver.ProbeAsync(SetupServer.Admin);
        var cleaned = await scene.Driver.CleanAsync(null, there.Session, CleanData.Everything);
        Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
        var cleanedAt = DateTime.UtcNow;
        var again = await scene.Driver.ProbeOkAsync(SetupServer.Admin);
        var setUp = await scene.Driver.SetUpAsync(again.Session!, "Second server");

        Assert.True(setUp.Failure is null, $"the setup after the clean failed: {setUp.Failure}");
        // Past the clean's delay: the setup's jobs are there, the clean's are gone.
        var wait = cleanedAt + TimeSpan.FromSeconds(30) - DateTime.UtcNow;
        if (wait > TimeSpan.Zero) await Task.Delay(wait);
        Assert.Equal("done 0", (await scene.Server.RunAsync("cat /run/agents-toolkit-remote/jobs/update.status")).Trim());
        Assert.False(await scene.Server.HoldsAsync("test -e /run/agents-toolkit-remote/jobs/clean.status"),
            "the clean's files stayed");
        await scene.CleanAndCompareAsync(setUp.Machine!.Id);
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

    /// <summary>
    ///     Another package manager's run holds dpkg's lock (as the daily unattended-upgrade does on a real Ubuntu): setup's
    ///     packages step and the clean's purge wait for it instead of failing or taking the packages for kept.
    /// </summary>
    [Theory]
    [InlineData("debian:12-slim")]
    [InlineData("ubuntu:24.04")]
    public async Task Another_package_manager_s_run_is_waited_for_by_setup_and_clean(string image)
    {
        await using var scene = await SceneAsync(image, SudoKind.Classic);
        var probe = await scene.Driver.ProbeOkAsync(SetupServer.Admin);

        await scene.Server.RunAsync(BusyDpkg.Hold);
        var setUp = await scene.Driver.SetUpAsync(probe.Session!, "Busy server");
        Assert.True(setUp.Failure is null, $"the setup failed: {setUp.Failure}");
        Assert.Contains("waiting for its lock", scene.Backend.OutputOf(scene.Driver.LastRun, SetupStep.Packages));

        await scene.Server.RunAsync(BusyDpkg.Hold);
        var cleaned = await scene.Driver.CleanAsync(setUp.Machine!.Id, null, CleanData.Everything);
        Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
        Assert.Contains("waiting for its lock", scene.Backend.OutputOf(scene.Driver.LastRun, SetupStep.Clean));
        Assert.Empty(cleaned.KeptPackages);

        await scene.Server.RunAsync(BusyDpkg.Gone);
        await scene.CompareAsync();
    }

    /// <summary>
    ///     A step whose session is terminated (logind's terminate-user signals every process of the session: the wrapper
    ///     and the step) leaves no wrapper folder with the step's script behind, and prints no exit line, so the tray takes
    ///     the session for lost and follows the step's job again. Seen on a real Ubuntu: the folder stayed (dash runs no
    ///     EXIT trap when a signal ends it).
    /// </summary>
    [Theory]
    [InlineData("debian:12-slim")]
    [InlineData("ubuntu:24.04")]
    public async Task A_step_ended_by_a_signal_leaves_no_wrapper_folder_and_no_exit_line(string image)
    {
        await using var scene = await SceneAsync(image, SudoKind.Classic);
        var script = RootWrapper.Bytes("#!/bin/sh\necho started\nsleep 60\n");
        var command = Convert.ToBase64String(Encoding.UTF8.GetBytes(RootWrapper.Command(script, false).Text));
        var payload = Convert.ToBase64String(RootWrapper.Payload(null, script));
        await scene.Server.RunAsync(
            $"echo {command} | base64 -d > /root/at-wrap.sh && echo {payload} | base64 -d > /root/at-payload && " +
            "(setsid sh /root/at-wrap.sh < /root/at-payload > /root/at-out 2>&1 &) && " +
            "i=0; until grep -qs started /root/at-out || [ $i -ge 50 ]; do sleep 0.2; i=$((i + 1)); done; grep -qs started /root/at-out");
        Assert.True(await scene.Server.HoldsAsync("ls -d /tmp/tmp.* > /dev/null 2>&1"), "the wrapper made no folder");

        // As terminate-user does: every process of the session's group gets SIGTERM (dash's kill takes no "--").
        await scene.Server.RunAsync(
            "p=$(grep -l agents-toolkit-wrappe[r] /proc/[0-9]*/cmdline | head -n 1 | cut -d/ -f3) && [ -n \"$p\" ] && kill -TERM -\"$p\" && sleep 2");

        Assert.False(await scene.Server.HoldsAsync("ls -d /tmp/tmp.* > /dev/null 2>&1"), "the wrapper's folder stayed");
        Assert.DoesNotContain(RemoteCommand.ExitMarker, await scene.Server.RunAsync("cat /root/at-out"));
        await scene.Server.RunAsync("rm -f /root/at-wrap.sh /root/at-payload /root/at-out");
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
            Assert.True(await scene.Server.HoldsAsync($"test -x /home/agents-toolkit/.local/bin/{command}"), command);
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
