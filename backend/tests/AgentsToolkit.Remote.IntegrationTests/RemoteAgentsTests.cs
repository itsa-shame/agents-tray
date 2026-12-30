using System.Diagnostics;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using Xunit.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage R4's done-when (docs/remote-agents/PLAN.md) through the local backend's API, against a server set up by R3's
///     flow: the server's subscriptions, installs, usage and sessions in the local answers stamped with its machine; a CLI
///     installed, switched and uninstalled there and the sign-ins of a Claude folder and of Codex there, each through the terminal command
///     the backend would open (run here through ssh with a terminal on the server); a subscription id on both machines;
///     the link's states when the server's backend is killed, the server part is missing, the server freezes or needs an
///     update; this computer's answers never held back meanwhile; removing the machine dropping its data.
/// </summary>
[Trait("Needs", "Docker")]
public sealed class RemoteAgentsTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private const string Home = AgentStandIns.Home;

    /// <summary>The longest this computer's scan may take while a server is slow, gone or coming back.</summary>
    private static readonly TimeSpan LocalBound = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(90);

    private static readonly SessionsQuery Detailed = new(true, 10, 10);

    [Fact]
    public async Task A_server_s_data_comes_through_the_local_backend_and_its_clis_are_managed_from_here()
    {
        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync("debian:12-slim", password, SudoKind.Classic, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        await driver.TrustHostKeyAsync();
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        var machine = (await driver.SetUpAsync(probe.Session!, "Test server")).Machine!;

        await ConnectedAsync(backend, machine.Id);
        await AgentStandIns.InstallAsync(server);
        await TheServersSubscriptionsAreMergedAsync(backend, machine);
        await TheStatusLineNamesTheServersCliAsync(server);
        await CliControlManagesTheServersClaudeAsync(backend, machine);
        await SignInsRunThereAsync(backend, server, machine);
        await UsageAndSessionsComeThroughAsync(backend, server, machine);
        await AFocusWithNoTerminalAndAnUnknownMachineAsync(backend, machine);
        await KilledGoneAndFrozenServersHoldNothingBackAsync(backend, server, machine);
        await AnotherBuildNeedsAnUpdateAsync(backend, server, driver, machine);
        await RemovingTheMachineDropsItsDataAsync(backend, machine);
    }

    /// <summary>The server's subscriptions after this computer's, stamped; `main` on both machines kept apart.</summary>
    private static async Task TheServersSubscriptionsAreMergedAsync(TestBackend backend, ServerMachine machine)
    {
        await UntilAsync(() => backend.Client.State.Accounts.Find(machine.Id, AccountsState.MainId) is not null);
        var accounts = backend.Client.State.Accounts;
        Assert.Null(accounts.Find(AccountsState.MainId)!.MachineId);
        Assert.Equal(machine.Id + "/main", accounts.Find(machine.Id, AccountsState.MainId)!.Key);
        Assert.Contains(backend.Client.State.Servers, settings => settings.MachineId == machine.Id);

        await backend.Client.Settings.SetTileLookAsync(machine.Id, AccountsState.MainId, new TileLook(true, TileColor.Blue));
        Assert.True(backend.Client.State.Config.Tiles.IsHidden(machine.Id + "/main"));
        Assert.False(backend.Client.State.Config.Tiles.IsHidden(AccountsState.MainId));

        var team = await backend.Client.Subscriptions.AddWithFolderAsync(machine.Id, AgentKind.Codex, "Team", []);
        var localTeam = await backend.Client.Subscriptions.AddWithFolderAsync(null, AgentKind.Codex, "Team", []);
        Assert.True(team.IsOk, team.Error?.ToString());
        Assert.True(localTeam.IsOk, localTeam.Error?.ToString());
        Assert.All(team.Value!.Accounts, account => Assert.Equal(machine.Id, account.MachineId));
        await UntilAsync(() => backend.Client.State.Accounts.Find(machine.Id, "team") is not null);
        Assert.NotNull(backend.Client.State.Accounts.Find("team"));
        await backend.Client.Subscriptions.RemoveAsync(null, "team");
        Assert.NotNull(backend.Client.State.Accounts.Find(machine.Id, "team"));
        Assert.Null(backend.Client.State.Accounts.Find("team"));
    }

    /// <summary>The server's backend set Claude Code's status line to the server's CLI (no installer runs there).</summary>
    private async Task TheStatusLineNamesTheServersCliAsync(SetupServer server)
    {
        var settings = await server.RunAsync($"cat {Home}/.claude/settings.json || true");
        output.WriteLine("claude settings on the server: " + settings);
        Assert.Contains($"{Home}/.local/lib/agents-toolkit/current/agents-toolkit-cli", settings, StringComparison.Ordinal);
    }

    /// <summary>CLI Control on the server: its installs listed and stamped, Claude switched, removed, installed again.</summary>
    private async Task CliControlManagesTheServersClaudeAsync(TestBackend backend, ServerMachine machine)
    {
        var claude = await ClaudeAsync(backend, machine.Id);
        Assert.Equal("2.1.2", claude.Version);
        Assert.Equal(machine.Id, claude.MachineId);
        Assert.Equal($"{Home}/.local/bin/claude", claude.Executable);
        Assert.Contains(InstallMethod.Native, await backend.Client.Installations.InstallMethodsAsync(machine.Id, AgentKind.Claude));
        Assert.IsType<SwitchPlan.Run>(await backend.Client.Installations.PlanSwitchAsync(claude, "2.1.4"));

        var switched = await TerminalAsync(backend, () => backend.Client.Launch.SwitchAsync(claude, "2.1.4"));
        Assert.Contains("2.1.4", switched, StringComparison.Ordinal);
        Assert.Equal("2.1.4", (await ClaudeAsync(backend, machine.Id)).Version);

        var current = await ClaudeAsync(backend, machine.Id);
        await TerminalAsync(backend, () => backend.Client.Launch.UninstallAsync(current));
        Assert.DoesNotContain((await backend.Client.Installations.ScanAsync(machine.Id, AgentKind.Claude)).Installs,
            install => install.Method == InstallMethod.Native);

        var installed = await TerminalAsync(backend,
            () => backend.Client.Launch.InstallAsync(machine.Id, AgentKind.Claude, InstallMethod.Native));
        Assert.Contains("2.1.3", installed, StringComparison.Ordinal);
        Assert.Equal("2.1.3", (await ClaudeAsync(backend, machine.Id)).Version);

        var frozen = await backend.Client.Installations.SetFreezeAsync(machine.Id, AgentKind.Antigravity, true);
        Assert.Equal(machine.Id, frozen.MachineId);
        Assert.True((await backend.Client.Installations.SnapshotAsync(machine.Id)).FreezeOf(AgentKind.Antigravity).IsFrozen);
    }

    /// <summary>
    ///     A Claude subscription in a folder of its own and Codex's sign-in run on the server in a terminal here; their
    ///     results show there.
    /// </summary>
    private async Task SignInsRunThereAsync(TestBackend backend, SetupServer server, ServerMachine machine)
    {
        var added = await backend.Client.Subscriptions.AddWithFolderAsync(machine.Id, AgentKind.Claude, "Work", []);
        Assert.True(added.IsOk, added.Error?.ToString());
        await UntilAsync(() => backend.Client.State.Accounts.Find(machine.Id, "work") is not null);
        var claude = await TerminalAsync(backend, () => backend.Client.Launch.LaunchAsync(
                new LaunchRequest(Home, "work", null, AgentKind.Claude, true) { MachineId = machine.Id }),
            "Paste code here", "CODE1234");
        Assert.Contains("Login successful", claude, StringComparison.Ordinal);
        Assert.True(await server.HoldsAsync($"test -s {Home}/.local/share/AgentsToolkit/claude/work/.claude.json"));
        await UntilScanAsync(backend, s => s.FolderPlanOf(backend.Client.State.Accounts.Find(machine.Id, "work")!) ==
                                           AgentStandIns.Plan);

        var signIn = await TerminalAsync(backend, () => backend.Client.Launch.LaunchAsync(
            new LaunchRequest(Home, AccountsState.CodexMainId, null, AgentKind.Codex, true) { MachineId = machine.Id }));
        Assert.Contains("ABCD-EFGH", signIn, StringComparison.Ordinal);
        Assert.True(await server.HoldsAsync($"test -s {Home}/.codex/auth.json"));
        var scan = await UntilScanAsync(backend, s => s.SignedInOn(machine.Id).Contains(AgentKind.Codex));
        Assert.Contains(AgentKind.Codex, scan.InstalledOn(machine.Id));
    }

    /// <summary>A status line's limits and a running session of the server's, in this computer's scan; the session stopped from here.</summary>
    private async Task UsageAndSessionsComeThroughAsync(TestBackend backend, SetupServer server, ServerMachine machine)
    {
        await AgentStandIns.AsServiceUserAsync(server,
            "printf '%s' '{\"session_id\":\"11111111-2222-4333-8444-555555555555\",\"cwd\":\"/home/agents-toolkit\"," +
            "\"rate_limits\":{\"five_hour\":{\"used_percentage\":23.4,\"resets_at\":4102444800}," +
            "\"seven_day\":{\"used_percentage\":61,\"resets_at\":4102444800}}}' | " +
            ".local/lib/agents-toolkit/current/agents-toolkit-cli statusline");
        var limits = await UntilScanAsync(backend, s => s.Usage.ContainsKey(machine.Id + "/main"));
        var usage = limits.Usage[machine.Id + "/main"];
        Assert.Equal(machine.Id, usage.MachineId);
        Assert.Equal(23.4, usage.FiveHour!.Percent, 1);
        Assert.False(limits.Usage.ContainsKey(AccountsState.MainId) &&
                     limits.Usage[AccountsState.MainId].MachineId == machine.Id);

        var pid = (await AgentStandIns.AsServiceUserAsync(server, "nohup sleep 600 >/dev/null 2>&1 & echo $!")).Trim();
        var started = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        await AgentStandIns.AsServiceUserAsync(server,
            $"mkdir -p .claude/sessions && printf '%s' '{{\"pid\":{pid},\"sessionId\":\"11111111-2222-4333-8444-555555555556\"," +
            $"\"cwd\":\"/home/agents-toolkit\",\"startedAt\":{started},\"status\":\"busy\"}}' > .claude/sessions/{pid}.json");
        var running = await UntilScanAsync(backend, s => s.Sessions.Any(x => x.MachineId == machine.Id));
        var session = running.Sessions.Single(x => x.MachineId == machine.Id);
        Assert.Equal(int.Parse(pid, System.Globalization.CultureInfo.InvariantCulture), session.Pid);

        var stopped = await backend.Client.Sessions.StopAsync(
            new SessionStop(session.Pid, session.ProcStart, session.StartedAt, session.SessionId) { MachineId = machine.Id });
        Assert.IsType<SessionStopOutcome.Stopped>(stopped);
        await UntilScanAsync(backend, s => s.Sessions.All(x => x.MachineId != machine.Id));
    }

    /// <summary>
    ///     (R5 starts agents there and focuses their terminals: RemoteSessionsTests.) A server's session no terminal here
    ///     shows is not handled and opens nothing; a machine nobody set up is refused before anything runs.
    /// </summary>
    private static async Task AFocusWithNoTerminalAndAnUnknownMachineAsync(TestBackend backend, ServerMachine machine)
    {
        var terminals = backend.Terminals.Count;
        var focus = await backend.Client.Sessions.FocusAsync(machine.Id, 1);
        var unknown = await Assert.ThrowsAsync<BackendException>(() =>
            backend.Client.Installations.SnapshotAsync("nowhere"));

        Assert.Equal(SessionFocusOutcome.NotHandled, focus);
        Assert.Equal(BackendErrorCode.MachineUnavailable, unknown.Code);
        Assert.Equal(terminals, backend.Terminals.Count);
    }

    /// <summary>
    ///     The server's backend killed (connected again), the server part missing (unreachable, then back), the server
    ///     frozen (answers here stay quick, a call to it times out typed): this computer's scans stay under the bound.
    /// </summary>
    private async Task KilledGoneAndFrozenServersHoldNothingBackAsync(TestBackend backend, SetupServer server,
        ServerMachine machine)
    {
        var killed = await BackendPidAsync(server);
        await server.RunAsync("pkill -f '[a]gents-toolkit-server' || true");
        var back = Stopwatch.StartNew();
        while (await BackendPidAsync(server) is var pid && (pid.Length == 0 || pid == killed))
        {
            await QuickScanAsync(backend);
            if (back.Elapsed > Wait) throw new TimeoutException("no new backend on the server");
        }

        await StatesWhileQuickAsync(backend, machine.Id, MachineConnectionState.Connected);
        output.WriteLine($"the server's backend {killed} killed; {await BackendPidAsync(server)} serves again after {back.ElapsedMilliseconds} ms");

        await server.RunAsync($"mv {Home}/.local/lib/agents-toolkit/current {Home}/.local/lib/agents-toolkit/current.off && " +
                              "pkill -f '[a]gents-toolkit-server' || true");
        var gone = await StatesWhileQuickAsync(backend, machine.Id, MachineConnectionState.Unreachable);
        Assert.Equal(ServerProblem.NotInstalled, gone.Problem);
        var stale = await backend.Client.Sessions.ScanAsync(Detailed);
        Assert.True(stale.ServerOf(machine.Id)?.Stale ?? true);
        Assert.DoesNotContain(stale.Sessions, s => s.MachineId == machine.Id);
        Assert.NotNull(backend.Client.State.Accounts.Find(machine.Id, AccountsState.MainId));
        await Assert.ThrowsAsync<BackendException>(() => backend.Client.Installations.SnapshotAsync(machine.Id));

        await server.RunAsync($"mv {Home}/.local/lib/agents-toolkit/current.off {Home}/.local/lib/agents-toolkit/current");
        await StatesWhileQuickAsync(backend, machine.Id, MachineConnectionState.Connected);

        await server.PauseAsync();
        try
        {
            var watch = Stopwatch.StartNew();
            var call = backend.Client.Installations.SnapshotAsync(machine.Id);
            while (watch.Elapsed < TimeSpan.FromSeconds(8)) await QuickScanAsync(backend);
            Assert.False(call.IsCompleted);
        }
        finally
        {
            await server.UnpauseAsync();
        }

        await StatesWhileQuickAsync(backend, machine.Id, MachineConnectionState.Connected);
    }

    /// <summary>
    ///     A server part of another build (this build's files with the protocol assembly of an older-looking build):
    ///     needs an update, with the server's build; machines.update brings it back connected.
    /// </summary>
    private async Task AnotherBuildNeedsAnUpdateAsync(TestBackend backend, SetupServer server, SetupDriver driver,
        ServerMachine machine)
    {
        using var scratch = new TempDir();
        var protocol = await OlderBuild.ProtocolAssemblyAsync(scratch.Path);
        await server.CopyAsync(protocol, "/tmp/AgentsToolkit.Protocol.dll");
        await server.RunAsync(
            $"cd {Home}/.local/lib/agents-toolkit && b=$(readlink current) && cp -a \"$b\" {OlderBuild.Build} && " +
            $"install -o agents-toolkit -g agents-toolkit -m 0644 /tmp/AgentsToolkit.Protocol.dll {OlderBuild.Build}/ && " +
            $"chown -R agents-toolkit:agents-toolkit {OlderBuild.Build} && ln -sfn {OlderBuild.Build} current && " +
            "pkill -f '[a]gents-toolkit-server' || true");

        var stale = await StatesWhileQuickAsync(backend, machine.Id, MachineConnectionState.NeedsUpdate);
        Assert.Equal(ServerProblem.OtherBuild, stale.Problem);
        Assert.Equal(OlderBuild.Build, stale.Build);

        var updated = await driver.UpdateAsync(machine.Id);
        Assert.Null(updated.Failure);
        await StatesWhileQuickAsync(backend, machine.Id, MachineConnectionState.Connected);
    }

    /// <summary>A removed machine's subscriptions, settings and scan part are gone; the local choices about it too.</summary>
    private static async Task RemovingTheMachineDropsItsDataAsync(TestBackend backend, ServerMachine machine)
    {
        await backend.Client.Machines.RemoveAsync(machine.Id);

        await UntilAsync(() => backend.Client.State.Accounts.Accounts.All(account => account.MachineId != machine.Id));
        Assert.DoesNotContain(backend.Client.State.Servers, settings => settings.MachineId == machine.Id);
        Assert.DoesNotContain(backend.Client.State.Config.Tiles.Entries, entry => entry.Key.StartsWith(machine.Id + "/",
            StringComparison.Ordinal));
        var scan = await backend.Client.Sessions.ScanAsync(Detailed);
        Assert.Null(scan.ServerOf(machine.Id));
        Assert.DoesNotContain(scan.Usage.Keys, key => key.StartsWith(machine.Id + "/", StringComparison.Ordinal));
    }

    /// <summary>
    ///     A terminal the backend opens for the server (started, recorded, not shown), run through ssh with a terminal on the
    ///     server; its output.
    /// </summary>
    private async Task<string> TerminalAsync(TestBackend backend, Func<Task<LaunchOutcome>> open, string? after = null,
        params string[] lines)
    {
        var before = backend.Terminals.Count;
        var outcome = await open();
        Assert.IsType<LaunchOutcome.Started>(outcome);
        var terminal = Assert.Single(backend.Terminals.Skip(before));
        output.WriteLine("terminal: " + terminal.FileName + " " + string.Join(' ', terminal.Arguments));
        var text = await ServerTerminal.RunAsync(terminal, TimeSpan.FromSeconds(90), after, lines);
        output.WriteLine(text);
        return text;
    }

    /// <summary>The server-mode backend's pid on the server; empty while none runs.</summary>
    private static async Task<string> BackendPidAsync(SetupServer server)
    {
        return (await server.RunAsync("pgrep -f '[a]gents-toolkit-server' || true")).Trim();
    }

    private static async Task<AgentInstall> ClaudeAsync(TestBackend backend, string machineId)
    {
        var installs = await backend.Client.Installations.ScanAsync(machineId, AgentKind.Claude);
        Assert.Equal(machineId, installs.MachineId);
        return Assert.Single(installs.Installs, install => install.Method == InstallMethod.Native);
    }

    private async Task ConnectedAsync(TestBackend backend, string machineId)
    {
        var watch = Stopwatch.StartNew();
        await UntilAsync(async () => (await StateAsync(backend, machineId))?.IsConnected == true);
        output.WriteLine($"connected {watch.ElapsedMilliseconds} ms after the setup");
    }

    /// <summary>Scans until the machine's link is in <paramref name="wanted" />, each scan under the bound; the state then.</summary>
    private async Task<MachineConnection> StatesWhileQuickAsync(TestBackend backend, string machineId,
        MachineConnectionState wanted)
    {
        var watch = Stopwatch.StartNew();
        var seen = new List<MachineConnectionState>();
        while (watch.Elapsed < Wait)
        {
            await QuickScanAsync(backend);
            if (await StateAsync(backend, machineId) is { } state)
            {
                if (seen.Count == 0 || seen[^1] != state.State) seen.Add(state.State);
                if (state.State == wanted)
                {
                    output.WriteLine($"{machineId}: {string.Join(" > ", seen)} in {watch.ElapsedMilliseconds} ms");
                    return state;
                }
            }

            await Task.Delay(200);
        }

        throw new TimeoutException($"{machineId} did not come to {wanted}: {string.Join(" > ", seen)}");
    }

    /// <summary>One scan of this computer (with the servers' parts as they stand), which must answer within the bound.</summary>
    private static async Task<SessionsSnapshot> QuickScanAsync(TestBackend backend)
    {
        var watch = Stopwatch.StartNew();
        var scan = await backend.Client.Sessions.ScanAsync(Detailed);
        Assert.True(watch.Elapsed < LocalBound, $"this computer's scan took {watch.ElapsedMilliseconds} ms");
        return scan;
    }

    private static async Task<SessionsSnapshot> UntilScanAsync(TestBackend backend, Func<SessionsSnapshot, bool> wanted)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            var scan = await QuickScanAsync(backend);
            if (wanted(scan)) return scan;
            if (watch.Elapsed > Wait) throw new TimeoutException("the scan did not show it");

            await Task.Delay(500);
        }
    }

    private static async Task<MachineConnection?> StateAsync(TestBackend backend, string machineId)
    {
        return (await backend.Client.Machines.ListAsync()).FirstOrDefault(m => m.Id == machineId)?.Connection;
    }

    private static Task UntilAsync(Func<bool> condition)
    {
        return UntilAsync(() => Task.FromResult(condition()));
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
