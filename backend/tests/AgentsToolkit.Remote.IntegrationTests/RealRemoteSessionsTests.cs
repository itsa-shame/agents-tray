using System.Runtime.Versioning;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage R5 on a real machine with systemd (docs/remote-agents/PLAN.md), named by <see cref="RealServer" />'s
///     variables (without them the test does nothing): set up with the three agents, each started there through the
///     local backend's API and the real local runner in a pseudo console here; the agents are not signed in, so each
///     shows its own first screen, which is enough: the tmux server in a scope of the service user's manager, the local
///     ssh killed (the session goes on), every login session of the service user ended (the tmux server survives),
///     attached again with the same screen, stopped. Cleaned fully at the end.
/// </summary>
[Trait("Needs", "Server")]
[Collection(ServerCollection.Name)]
[SupportedOSPlatform("windows")]
public sealed class RealRemoteSessionsTests(ServerPackage package, ITestOutputHelper output)
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task Each_agent_runs_in_the_tray_s_tmux_outlives_its_connection_and_every_logout_and_stops()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var log = RunLog.Open(output);
        using var loggers = OutputLoggers.For(log.AsOutput());
        using var server = RealServer.FromEnvironment(loggers.CreateLogger<RealRemoteSessionsTests>());
        if (server is null)
        {
            output.WriteLine($"{RealServer.AddressVariable} and the other variables name no server: nothing to do.");
            return;
        }

        using var local = new TempDir();
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var run = await RealRun.StartAsync(server, backend, local, loggers, log, [.. AgentKinds.All]);
        var (key, probe) = await log.StageAsync("host key, key, probe", run.ProbeAsync);
        var machine = await log.StageAsync("setUp with the three agents", () => run.SetUpAsync(probe, key, false));
        try
        {
            await log.StageAsync("connected", () => run.MergedAsync(machine));
            var folder = Directory.CreateDirectory(local.Combine("Projects", "site")).FullName;
            var sessions = new SessionDriver(backend, server, machine, folder, log.AsOutput());
            foreach (var agent in AgentKinds.All)
                await log.StageAsync($"{AgentKinds.Code(agent)}: launch, detach, logout, attach, stop",
                    () => OneAgentAsync(sessions, server, machine, folder, agent, log.AsOutput()));
        }
        finally
        {
            await log.StageAsync("full clean through the helper", () => run.FullCleanThroughHelperAsync(machine, key));
        }
    }

    private static async Task OneAgentAsync(SessionDriver sessions, RealServer server, ServerMachine machine,
        string folder, AgentKind agent, ITestOutputHelper output)
    {
        var request = new LaunchRequest(folder, AccountsState.MainIdOf(agent), null, agent) { MachineId = machine.Id };
        await using var first = await sessions.OpenLaunchAsync(request);
        var screen = await ScreenAsync(sessions, first.Launch);
        output.WriteLine($"{AgentKinds.Code(agent)}'s first screen there:\n{screen}");
        var scanned = await ScannedAsync(sessions, machine, first.Launch);
        output.WriteLine(scanned is null
            ? "  not in the server's scan (no session file before a sign-in): attached by its launch"
            : $"  in the scan: pid {scanned.Pid}, detached {scanned.IsDetached}");

        first.KillSsh();
        Assert.NotNull(await first.Console.ExitAsync(TimeSpan.FromSeconds(30)));
        if (scanned is not null) await sessions.UntilAsync(first.Launch, s => s.IsDetached, TimeSpan.FromSeconds(15));

        await EveryLoginEndsAsync(server, output);
        Assert.True(await sessions.TmuxHasAsync(first.Launch), "the session did not outlive the logouts");
        await TheTmuxServerIsInAUserScopeAsync(server, output);

        // The logouts ended the relay's login too: the link comes back, and its next scan shows the session, detached.
        if (scanned is not null) scanned = await sessions.UntilAsync(first.Launch, s => s.IsDetached, Wait);
        await using var again = scanned is null
            ? sessions.AttachByLaunch(first.Launch, request)
            : await AttachAsync(sessions, machine, scanned.Pid);
        var line = FirstLine(screen);
        Assert.True(await again.Console.WaitForAsync(line, Wait), $"not the same screen: {again.Console.Text}");

        await StopAsync(sessions, server, machine, first.Launch, scanned);
        Assert.Equal(0, await again.Console.ExitAsync(TimeSpan.FromSeconds(30)));
        Assert.False(await sessions.TmuxHasAsync(first.Launch));
    }

    /// <summary>The session's screen once the agent drew something on it.</summary>
    private static async Task<string> ScreenAsync(SessionDriver sessions, string launch)
    {
        var until = DateTime.UtcNow + Wait;
        while (DateTime.UtcNow < until)
        {
            if (await sessions.TmuxHasAsync(launch) && (await sessions.ScreenAsync(launch)).Trim() is { Length: > 20 } text)
            {
                await Task.Delay(TimeSpan.FromSeconds(3));
                return await sessions.ScreenAsync(launch);
            }

            await Task.Delay(500);
        }

        throw new TimeoutException($"session {launch} showed nothing");
    }

    /// <summary>
    ///     With no terminal attached and every login ended, what is left of the tray's tmux (its server) runs in a scope of
    ///     the service user's manager (systemd-run --user --scope).
    /// </summary>
    private static async Task TheTmuxServerIsInAUserScopeAsync(RealServer server, ITestOutputHelper output)
    {
        var cgroup = await server.RunAsync(
            $"for p in $(pgrep -u agents-toolkit -f '{SessionDriver.Socket}'); do cat /proc/$p/cgroup; done | sort -u");
        output.WriteLine("  the tmux server's cgroup: " + cgroup.Trim());
        Assert.Matches(@"user@\d+\.service/.*\.scope", cgroup);
    }

    /// <summary>Every login session of the service user ended, as when each of its connections logs out.</summary>
    private static async Task EveryLoginEndsAsync(RealServer server, ITestOutputHelper output)
    {
        var ended = await server.RunAsync(
            "for s in $(loginctl list-sessions --no-legend | awk '$3 == \"agents-toolkit\" {print $1}'); do " +
            "loginctl terminate-session \"$s\" && echo \"$s\"; done; sleep 3; loginctl show-user agents-toolkit -p State || true");
        output.WriteLine("  the service user's sessions ended: " + ended.ReplaceLineEndings(" ").Trim());
    }

    private static async Task<ActiveSession?> ScannedAsync(SessionDriver sessions, ServerMachine machine, string launch)
    {
        var until = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (DateTime.UtcNow < until)
        {
            var scan = await sessions.Backend.Client.Sessions.ScanAsync(new SessionsQuery(false, 0, 0));
            if (scan.Sessions.FirstOrDefault(s => s.MachineId == machine.Id && s.Launch == launch) is { } session)
                return session;

            await Task.Delay(1000);
        }

        return null;
    }

    private static async Task<LocalTerminal> AttachAsync(SessionDriver sessions, ServerMachine machine, int pid)
    {
        var before = sessions.Backend.Terminals.Count;
        Assert.IsType<LaunchOutcome.Started>(await sessions.Backend.Client.Sessions.AttachAsync(machine.Id, pid));
        var terminal = Assert.Single(sessions.Backend.Terminals.Skip(before));
        var words = terminal.Arguments.ToList();
        var cli = words.FindIndex(word => word.Equals(TestBackend.Cli, StringComparison.OrdinalIgnoreCase));
        var console = PseudoConsole.Start(WindowsCommandLine.Of(words.Skip(cli)), words[words.IndexOf("-d") + 1],
            sessions.Backend.CliEnvironment);
        var launch = words[words.IndexOf("--launch") + 1];
        return new LocalTerminal(sessions, console, launch);
    }

    /// <summary>Stop from the card when the scan has the session; else tmux ends it (as a person would there).</summary>
    private static async Task StopAsync(SessionDriver sessions, RealServer server, ServerMachine machine, string launch,
        ActiveSession? scanned)
    {
        if (scanned is not null)
        {
            var outcome = await sessions.Backend.Client.Sessions.StopAsync(
                new SessionStop(scanned.Pid, scanned.ProcStart, scanned.StartedAt, scanned.SessionId)
                    { MachineId = machine.Id });
            Assert.IsType<SessionStopOutcome.Stopped>(outcome);
            return;
        }

        await server.RunAsync($"runuser -u agents-toolkit -- tmux -S {SessionDriver.Socket} kill-session -t ={launch}");
    }

    private static string FirstLine(string screen)
    {
        return screen.Split('\n').Select(line => line.Trim()).First(line => line.Length > 8);
    }
}
