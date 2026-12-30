using System.Diagnostics;
using System.Runtime.Versioning;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using Xunit.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage R5's done-when (docs/remote-agents/PLAN.md) through the local backend's API and the real local runner, run in
///     a pseudo console here as a terminal would run it (no window): an agent started on the server in the tray's tmux,
///     typed into, its connection dropped (the session goes on, detached), attached again with the same screen, focused,
///     two sessions of one subscription, the server's backend restarted under them, one ending by itself, one stopped from
///     here; a launch while the server is unreachable starts nothing; a server terminal's command ends with its ssh.
/// </summary>
[Trait("Needs", "Docker")]
[SupportedOSPlatform("windows")]
public sealed class RemoteSessionsTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private const string Home = AgentStandIns.Home;
    private const string Socket = Home + "/.local/share/AgentsToolkit/tmux/sessions";

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    /// <summary>How soon a session counts as detached once its local terminal is gone.</summary>
    private static readonly TimeSpan DetachBound = TimeSpan.FromSeconds(15);


    [Theory]
    [InlineData("ubuntu:22.04")]
    [InlineData("ubuntu:26.04")]
    public async Task An_agent_runs_on_the_server_survives_its_connection_attaches_again_and_stops_from_here(string image)
    {
        if (!OperatingSystem.IsWindows()) return;

        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync(image, password, SudoKind.Classic, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        await driver.TrustHostKeyAsync();
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        var machine = (await driver.SetUpAsync(probe.Session!, "Test server")).Machine!;
        await UntilAsync(async () => (await backend.Client.Machines.ListAsync())
            .Any(m => m.Id == machine.Id && m.Connection?.IsConnected == true));
        await AgentStandIns.InstallAsync(server);
        var folder = Directory.CreateDirectory(local.Combine("Projects", "site")).FullName;
        var sessions = new SessionDriver(backend, server, machine, folder, output);

        await UnreachableStartsNothingAsync(backend, server, sessions);
        await using var first = await sessions.LaunchAsync();
        await first.TypeAsync("hello");
        await DroppedConnectionDetachesAsync(sessions, first);
        await using var again = await sessions.AttachAgainAsync(first);
        await FocusGoesToTheLocalRunnerAsync(backend, machine, again);
        await using var second = await sessions.LaunchAsync();
        Assert.NotEqual(first.Launch, second.Launch);
        await BackendRestartedUnderTheSessionsAsync(server, sessions, again, second);
        await AnAgentEndingEndsItsTerminalAsync(sessions, second);
        await StopFromHereEndsAllOfItAsync(backend, server, sessions, again);
        await AServerTerminalEndsWithItsSshAsync(backend, server, machine);
        Assert.Contains("no server running", await server.RunAsync(
            $"runuser -u agents-toolkit -- tmux -S {Socket} list-sessions 2>&1 || true"), StringComparison.Ordinal);
    }

    /// <summary>The server's part moved away: a launch there is refused as unavailable and nothing opens here.</summary>
    private async Task UnreachableStartsNothingAsync(TestBackend backend, SetupServer server, SessionDriver sessions)
    {
        await server.RunAsync($"mv {Home}/.local/lib/agents-toolkit/current {Home}/.local/lib/agents-toolkit/current.off && " +
                              "pkill -f '[a]gents-toolkit-server' || true");
        await UntilAsync(async () => (await backend.Client.Machines.ListAsync())
            .Any(m => m.Id == sessions.Machine.Id && m.Connection?.State == MachineConnectionState.Unreachable));
        var terminals = backend.Terminals.Count;

        var refused = await Assert.ThrowsAsync<BackendException>(() => backend.Client.Launch.LaunchAsync(sessions.Request));

        Assert.Equal(BackendErrorCode.MachineUnavailable, refused.Code);
        Assert.Equal(terminals, backend.Terminals.Count);
        await server.RunAsync($"mv {Home}/.local/lib/agents-toolkit/current.off {Home}/.local/lib/agents-toolkit/current");
        await UntilAsync(async () => (await backend.Client.Machines.ListAsync())
            .Any(m => m.Id == sessions.Machine.Id && m.Connection?.IsConnected == true));
    }

    /// <summary>The local ssh killed: the local runner ends, the session is detached within the bound, the agent lives.</summary>
    private async Task DroppedConnectionDetachesAsync(SessionDriver sessions, LocalTerminal terminal)
    {
        var watch = Stopwatch.StartNew();
        terminal.KillSsh();

        var code = await terminal.Console.ExitAsync(TimeSpan.FromSeconds(30));
        Assert.NotNull(code);
        var detached = await sessions.UntilAsync(terminal.Launch, session => session.IsDetached, DetachBound);
        output.WriteLine($"ssh killed: the runner ended with {code}, detached after {watch.ElapsedMilliseconds} ms");
        Assert.True(await sessions.AgentRunsAsync(detached.Pid));
        Assert.True(await sessions.TmuxHasAsync(terminal.Launch));
    }

    /// <summary>Focus of an attached server session goes to its local runner (no window here: named for the client).</summary>
    private async Task FocusGoesToTheLocalRunnerAsync(TestBackend backend, ServerMachine machine, LocalTerminal terminal)
    {
        var session = await terminal.Driver.UntilAsync(terminal.Launch, s => !s.IsDetached, Wait);

        var outcome = await backend.Client.Sessions.FocusAsync(machine.Id, session.Pid);

        output.WriteLine($"focus: handled {outcome.Handled}, window {outcome.Window}, local pid {outcome.LocalPid}");
        Assert.True(outcome.Handled || outcome.LocalPid == terminal.Console.ProcessId);
    }

    /// <summary>The server's backend killed: a new one serves, the sessions' runners attach to it, their launches come back.</summary>
    private async Task BackendRestartedUnderTheSessionsAsync(SetupServer server, SessionDriver sessions,
        params LocalTerminal[] terminals)
    {
        var watch = Stopwatch.StartNew();
        await server.RunAsync("pkill -f '[a]gents-toolkit-server' || true");
        await Task.Delay(TimeSpan.FromSeconds(1));
        foreach (var terminal in terminals)
            await sessions.UntilAsync(terminal.Launch, session => !session.IsDetached, Wait);
        output.WriteLine($"the server's backend killed: both sessions back with their launches in {watch.ElapsedMilliseconds} ms");
    }

    /// <summary>The agent ends by itself: its run, its tmux session and the local runner end with 0.</summary>
    private async Task AnAgentEndingEndsItsTerminalAsync(SessionDriver sessions, LocalTerminal terminal)
    {
        terminal.Console.Type("exit\r");

        Assert.Equal(0, await terminal.Console.ExitAsync(Wait));
        await sessions.UntilGoneAsync(terminal.Launch);
        Assert.False(await sessions.TmuxHasAsync(terminal.Launch));
    }

    /// <summary>Stop from here: the agent's process group gone, the tmux session gone, the local runner ends with 0.</summary>
    private async Task StopFromHereEndsAllOfItAsync(TestBackend backend, SetupServer server, SessionDriver sessions,
        LocalTerminal terminal)
    {
        var session = await sessions.UntilAsync(terminal.Launch, s => !s.IsDetached, Wait);
        var watch = Stopwatch.StartNew();

        var stopped = await backend.Client.Sessions.StopAsync(
            new SessionStop(session.Pid, session.ProcStart, session.StartedAt, session.SessionId)
                { MachineId = sessions.Machine.Id });

        Assert.IsType<SessionStopOutcome.Stopped>(stopped);
        Assert.Equal(0, await terminal.Console.ExitAsync(TimeSpan.FromSeconds(20)));
        output.WriteLine($"stopped: the local runner ended after {watch.ElapsedMilliseconds} ms");
        Assert.False(await sessions.AgentRunsAsync(session.Pid));
        Assert.False(await sessions.TmuxHasAsync(terminal.Launch));
        await sessions.UntilGoneAsync(terminal.Launch);
        Assert.Equal("", (await server.RunAsync("pgrep -u agents-toolkit -f '[a]gents-toolkit-cli run' || true")).Trim());
    }

    /// <summary>A server terminal (Claude's sign-in) whose ssh goes: its command on the server ends too.</summary>
    private async Task AServerTerminalEndsWithItsSshAsync(TestBackend backend, SetupServer server, ServerMachine machine)
    {
        var before = backend.Terminals.Count;
        Assert.IsType<LaunchOutcome.Started>(await backend.Client.Launch.LaunchAsync(
            new LaunchRequest(Home, AccountsState.MainId, null, AgentKind.Claude, true) { MachineId = machine.Id }));
        var terminal = Assert.Single(backend.Terminals.Skip(before));
        var (ssh, arguments) = ServerTerminal.SshOf(terminal);
        using var console = PseudoConsole.Start(WindowsCommandLine.Of([ssh, .. arguments]), backend.Home,
            backend.CliEnvironment);
        Assert.True(await console.WaitForAsync("Paste code here", Wait), console.Text);
        Assert.NotEqual("", (await server.RunAsync("pgrep -u agents-toolkit -f 'auth login' || true")).Trim());

        console.Close();

        await UntilAsync(async () => (await server.RunAsync("pgrep -u agents-toolkit -f 'auth login' || true")).Trim() == "");
        output.WriteLine("the sign-in's terminal closed: nothing of it is left on the server");
    }

    private static async Task UntilAsync(Func<Task<bool>> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!await condition())
        {
            if (watch.Elapsed > Wait) throw new TimeoutException("the condition did not come true in time");

            await Task.Delay(250);
        }
    }
}
