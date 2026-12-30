using System.Text.RegularExpressions;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>The stages of <see cref="RealServerTests" />, sharing the machine, the backend, the log and the first snapshot.</summary>
internal sealed partial class RealRun
{
    private const string Home = RealServerChecks.Home;

    private const string Name = "Real server";

    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(10);

    private readonly AgentKind[] _agents;
    private readonly TestBackend _backend;
    private readonly SetupDriver _driver;
    private readonly ServerSnapshot _first;
    private readonly IReadOnlyList<string> _leftOut;
    private readonly TempDir _local;
    private readonly RunLog _log;
    private readonly ILoggerFactory _loggers;
    private readonly HashSet<string> _packages = new(StringComparer.Ordinal);
    private readonly RealServer _server;
    private readonly HashSet<string> _uids = new(StringComparer.Ordinal);

    private RealRun(RealServer server, TestBackend backend, TempDir local, ILoggerFactory loggers, RunLog log,
        AgentKind[] agents, IReadOnlyList<string> leftOut, ServerSnapshot first)
    {
        _server = server;
        _backend = backend;
        _local = local;
        _loggers = loggers;
        _log = log;
        _agents = agents;
        _leftOut = leftOut;
        _first = first;
        _driver = new SetupDriver(backend, server, server.Password, log.AsOutput());
    }

    public static async Task<RealRun> StartAsync(RealServer server, TestBackend backend, TempDir local,
        ILoggerFactory loggers, RunLog log, AgentKind[] agents)
    {
        backend.Client.Machines.Progress += (_, progress) => log.Line(progress.Output is { } said
            ? $"  | {said}"
            : $"{progress.Run} {progress.Step}{(progress.Agent is { } agent ? $" {agent}" : "")}: {progress.State}" +
              (progress.Failure is { } failure ? $" ({failure})" : ""));
        var leftOut = await RealServerChecks.LeftOutAsync(server);
        log.Line("snapshots leave out: " + string.Join(", ", leftOut));
        var first = await log.StageAsync("first snapshot", () => ServerSnapshot.TakeAsync(server, leftOut));
        log.Line($"first snapshot: {first.Lines.Count} lines");
        return new RealRun(server, backend, local, loggers, log, agents, leftOut, first);
    }

    /// <summary>The host key read and trusted, a new key made in the scratch key folder, the probe checked.</summary>
    public async Task<(PublicKeyFile Key, MachineProbe Probe)> ProbeAsync()
    {
        await _driver.TrustHostKeyAsync();
        var key = await _backend.Client.Machines.CreateKeyAsync();
        _log.Line($"key: {key.Path} {key.Type} {key.Fingerprint}");
        Assert.NotNull(key.IdentityFile);
        Assert.StartsWith(_backend.KeyFolder, key.Path, StringComparison.Ordinal);
        Assert.Contains(await _backend.Client.Machines.PublicKeysAsync(), item => item.Path == key.Path);

        var probe = await _driver.ProbeOkAsync(_server.Login);
        _log.Line($"probe: {probe}");
        await RealServerChecks.CheckProbeAsync(_server, probe, _log);
        Assert.Null(probe.Existing);
        return (key, probe);
    }

    public async Task<MachineProbe> ProbeAgainAsync(ExistingInstallKind? expected)
    {
        var probe = await _driver.ProbeOkAsync(_server.Login);
        _log.Line($"probe: {probe}");
        Assert.Equal(expected, probe.Existing?.Kind);
        return probe;
    }

    /// <summary>
    ///     A setup with the agents, watched; with <paramref name="cut" />, the setup login's sessions are terminated while
    ///     apt runs and the local ssh is killed while the first agent installs: each step must follow its job.
    /// </summary>
    public async Task<ServerMachine> SetUpAsync(MachineProbe probe, PublicKeyFile key, bool cut)
    {
        MachineRunOutcome outcome;
        IReadOnlyCollection<string> seen;
        await using (var watch = JobWatch.Start(_server, _log))
        {
            // Another package manager's run holds dpkg's lock, so the packages job is still waiting when its session goes.
            if (cut) await _server.RunAsync(BusyDpkg.Hold);
            var running = _driver.SetUpWithKeyAsync(probe.Session!, Name, key.Path, _agents);
            var setUp = _driver.LastRun;
            if (cut) await CutAsync(setUp, watch, running);
            outcome = await running;
            seen = watch.Seen;
        }

        if (cut)
        {
            await _server.RunAsync(BusyDpkg.Gone);
            // The terminated session's wrappers left no folder with their step's script (this look's own is $0's).
            var left = await _server.RunAsync(
                $"find /tmp -maxdepth 1 -name 'tmp.*' -user {_server.Login} ! -path \"$(dirname \"$0\")\"");
            Assert.True(left.Trim().Length == 0, $"wrapper folders left: {left}");
        }

        Assert.True(outcome.Failure is null, $"the setup failed: {outcome.Failure}");
        var machine = Assert.IsType<ServerMachine>(outcome.Machine);
        Assert.Equal(BackendBuild.Current, machine.KnownBuild);
        Assert.Equal(
            [SetupStep.Prepare, SetupStep.Packages, SetupStep.ServiceUser, SetupStep.Linger, SetupStep.Helper,
                SetupStep.Upload, .. _agents.Length > 0 ? new[] { SetupStep.Agent } : [], SetupStep.Record, SetupStep.Verify],
            _backend.StepsOf(_driver.LastRun, StepState.Done));
        Assert.DoesNotContain(_server.Password, string.Join("\n", _backend.Progress.Select(item => item.Output)));
        // Root jobs run as transient system units, outside every login session (audit session unset). The cut setup
        // holds its packages job on dpkg's lock, so the watch sees it run; an uncut one may run its root jobs between
        // two looks (a few seconds when the packages are cached), and then there is nothing to look at.
        var caught = seen.Any(line => line.StartsWith("job ", StringComparison.Ordinal) &&
                                      line.Contains("cgroup=/system.slice/agents-toolkit-", StringComparison.Ordinal) &&
                                      line.Contains("sessionid=4294967295", StringComparison.Ordinal));
        if (cut) Assert.True(caught, "no root job was seen running as a system unit outside the login sessions");
        else if (!caught) _log.Line("no root job was caught running between the watch's looks");
        _log.Line("user jobs seen: " + string.Join(" || ", seen.Where(line => line.StartsWith("job agent-", StringComparison.Ordinal))));

        _uids.Add(await RealServerChecks.ServiceUidAsync(_server));
        _packages.UnionWith(await RealServerChecks.CheckInstalledAsync(_server, _log, BackendBuild.Current));
        return machine;
    }

    /// <summary>A setup without agents, for the clean through a setup login that follows.</summary>
    public async Task SetUpBareAsync(MachineProbe probe, PublicKeyFile key)
    {
        var outcome = await _driver.SetUpWithKeyAsync(probe.Session!, Name, key.Path);
        Assert.True(outcome.Failure is null, $"the setup failed: {outcome.Failure}");
        _uids.Add(await RealServerChecks.ServiceUidAsync(_server));
        _packages.UnionWith(await RealServerChecks.CheckInstalledAsync(_server, _log, BackendBuild.Current));
    }

    /// <summary>As the service user with the key: the agents and bwrap; then relay: hello, sessions, installs.</summary>
    public async Task VerifyAsync(ServerMachine machine, PublicKeyFile key)
    {
        var (code, said) = await _server.AsServiceUserAsync(key.IdentityFile!,
            "for c in claude codex agy; do [ -x \"$HOME/.local/bin/$c\" ] && echo \"$c: $(\"$HOME/.local/bin/$c\" --version 2>&1 | head -n 1)\"; done; " +
            "bwrap --ro-bind / / true && echo 'bwrap: ok'; " +
            "find \"$HOME/.local/share/AgentsToolkit\" -maxdepth 2 -printf '%m %u %p\\n' | sort -k3");
        _log.Line("as the service user: " + said.ReplaceLineEndings(" | "));
        Assert.Equal(0, code);
        Assert.Contains("bwrap: ok", said);
        foreach (var agent in _agents) Assert.Contains(AgentKinds.CommandName(agent) + ": ", said);
        Assert.Contains($"700 agents-toolkit {Home}/.local/share/AgentsToolkit\n", said);

        await using var link = await Connector(machine).ConnectAsync(machine);
        var sessions = await link.Host.Scans.ScanAsync(new SessionsQuery(false), CancellationToken.None);
        Assert.Null(sessions.Error);
        _log.Line($"relay: hello passed the build check ({machine.KnownBuild}), {sessions.Sessions.Count} sessions");
        foreach (var agent in _agents)
        {
            var installs = await link.Host.Installations.ScanAsync(agent, CancellationToken.None);
            _log.Line($"relay: {agent} installs: " +
                      string.Join(", ", installs.Installs.Select(item => $"{item.Method} {item.Executable} {item.Version}")) +
                      $"; on PATH: {installs.OnPath}");
        }
    }

    /// <summary>
    ///     The server part made to look older while a backend of it runs, then updated with the key alone: the helper's
    ///     update needs no password, <c>current</c> moves, the old folder and its backend go.
    /// </summary>
    public async Task UpdateAsync(ServerMachine machine)
    {
        await _server.RunAsync(
            $"cd {Home}/.local/lib/agents-toolkit && b=$(readlink current) && mv \"$b\" 0.9.0+old && ln -sfn 0.9.0+old current && " +
            "sed -i 's/^  \"build\": \".*\",$/  \"build\": \"0.9.0+old\",/' /var/lib/agents-toolkit-remote/install.json");
        var older = await ProbeAgainAsync(ExistingInstallKind.Older);
        Assert.Equal("0.9.0+old", older.Existing!.Build);

        await using var link = await Connector(machine).ConnectAsync(machine);
        await link.Host.Scans.ScanAsync(new SessionsQuery(false), CancellationToken.None);
        var oldBackend = (await _server.RunAsync(
            "for p in /proc/[0-9]*; do case \"$(readlink $p/exe 2>/dev/null)\" in */0.9.0+old/agents-toolkit-server) echo ${p#/proc/};; esac; done")).Trim();
        _log.Line($"the old build's backend: pid {oldBackend}");
        Assert.NotEqual("", oldBackend);

        var updated = await _driver.UpdateAsync(machine.Id);
        Assert.True(updated.Failure is null, $"the update failed: {updated.Failure}");
        Assert.Equal([SetupStep.Probe, SetupStep.Upload, SetupStep.Record, SetupStep.Verify],
            _backend.StepsOf(_driver.LastRun, StepState.Done));
        Assert.Equal(BackendBuild.Current, (await _server.RunAsync($"readlink {Home}/.local/lib/agents-toolkit/current")).Trim());
        Assert.False(await _server.HoldsAsync($"test -e {Home}/.local/lib/agents-toolkit/0.9.0+old"));
        Assert.Contains($"\"build\": \"{BackendBuild.Current}\"", await _server.RunAsync("cat /var/lib/agents-toolkit-remote/install.json"));
        Assert.True(await _server.HoldsAsync(
                $"i=0; while kill -0 {oldBackend} 2>/dev/null && [ $i -lt 15 ]; do sleep 1; i=$((i + 1)); done; ! kill -0 {oldBackend} 2>/dev/null"),
            "the old build's backend still runs");
    }

    /// <summary>A clean through the helper with the sign-ins unticked: the account stays with them and a cleaned record.</summary>
    public async Task PartialCleanAsync(ServerMachine machine)
    {
        await _server.RunAsync(
            $"runuser -u agents-toolkit -- sh -c 'cd {Home} && mkdir -p .claude/projects/p projects/site .local/share/AgentsToolkit/status && " +
            "echo s > .claude/.credentials.json && echo t > .claude/projects/p/1.jsonl && echo p > projects/site/a.txt && " +
            "echo r > .local/share/AgentsToolkit/status/1.json'");
        var cleaned = await _driver.CleanAsync(machine.Id, null, new CleanData(false, true, true));
        Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
        Assert.True(await _server.JobsEndedAsync(), "the helper's job did not end");

        var traces = await CompareAsync("after the partial clean");
        Assert.All(traces, line => Assert.True(SetupFlowTests.IsKeptPart(line), $"not kept on purpose: {line}"));
        Assert.Contains("\"state\": \"cleaned\"", await _server.RunAsync("cat /var/lib/agents-toolkit-remote/install.json"));
        Assert.True(await _server.HoldsAsync($"test -f {Home}/.claude/.credentials.json && test -f {Home}/.local/share/AgentsToolkit/settings.db"));
        Assert.False(await _server.HoldsAsync($"test -e {Home}/.claude/projects || test -e {Home}/projects || test -e {Home}/.local/share/AgentsToolkit/status"));
        Assert.False(await _server.HoldsAsync(
            $"test -e /var/lib/systemd/linger/agents-toolkit || test -e {RealServerChecks.Helper} || test -e {Home}/.local/bin || test -e {Home}/.local/state/claude"));
        _log.Line("after the partial clean: " + (await _server.RunAsync(
            "u=$(id -u agents-toolkit); echo \"manager $(systemctl is-active user@$u.service) runtime $(test -d /run/user/$u && echo yes || echo no)\"; " +
            "grep -l \"^Uid:[[:space:]]*$u[[:space:]]\" /proc/[0-9]*/status 2>/dev/null | wc -l")).ReplaceLineEndings(" | "));
    }

    /// <summary>
    ///     A full clean asked from the service user's own session (the account removed once that session ended), after
    ///     a tmux server and Codex's sandbox left their marks in /tmp; then everything checked gone and the snapshot.
    /// </summary>
    public async Task FullCleanThroughHelperAsync(ServerMachine machine, PublicKeyFile key)
    {
        var uid = await RealServerChecks.ServiceUidAsync(_server);
        var (_, marks) = await _server.AsServiceUserAsync(key.IdentityFile!,
            "tmux -L at-test new-session -d 'sleep 600' && tmux -L at-test ls; " +
            "[ -x \"$HOME/.local/bin/codex\" ] && { timeout 60 \"$HOME/.local/bin/codex\" sandbox -- true; echo \"codex sandbox: $?\"; }; " +
            "find /tmp /var/tmp -xdev -mindepth 1 -maxdepth 1 -uid \"$(id -u)\" | sort");
        _log.Line("before the clean, as the service user: " + marks.ReplaceLineEndings(" | "));

        MachineRunOutcome cleaned;
        await using (JobWatch.Start(_server, _log))
        {
            cleaned = await _driver.CleanAsync(machine.Id, null, CleanData.Everything);
        }

        Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
        Assert.True(await _server.JobsEndedAsync(), "the helper's job did not end");
        await RealServerChecks.CheckGoneAsync(_server, uid, _log);
        Assert.Empty(await CompareAsync("after the full clean through the helper"));
    }

    /// <summary>The clean through a setup login's wrapper (another install's, a broken one, or one without its rule).</summary>
    public async Task FullCleanThroughSessionAsync(MachineProbe probe)
    {
        var uid = await RealServerChecks.ServiceUidAsync(_server);
        var cleaned = await _driver.CleanAsync(null, probe.Session, CleanData.Everything);
        Assert.True(cleaned.Failure is null, $"the clean failed: {cleaned.Failure}");
        Assert.True(await _server.JobsEndedAsync(), "the helper's job did not end");
        await RealServerChecks.CheckGoneAsync(_server, uid, _log);
        Assert.Empty(await CompareAsync("after the full clean through the setup login"));
        Assert.True(await ServerSnapshot.BackupsNameNoServiceUser(_server));
    }

    /// <summary>
    ///     The setup login's sessions terminated while the packages job waits for dpkg's lock (the root job, a system
    ///     unit, lives on), then this process's ssh killed while the first agent installs (the user job lives on): each
    ///     step tries again, follows its job and gets its end; neither job starts twice.
    /// </summary>
    private async Task CutAsync(string setUp, JobWatch watch, Task<MachineRunOutcome> running)
    {
        await WaitForOutputAsync(setUp, SetupStep.Packages, null, running, "dpkg is busy");
        var rootJob = (await _server.RunAsync("cat /run/agents-toolkit-remote/jobs/packages.pid")).Trim();
        await _server.RunAsync($"systemd-run --quiet --collect --on-active=1 loginctl terminate-user {_server.Login}");
        _log.Line($"cut: terminate-user {_server.Login} in 1 s; the packages job is pid {rootJob}");

        string? userJob = null;
        if (_agents.Length > 0)
        {
            var first = _agents[0];
            await WaitForOutputAsync(setUp, SetupStep.Agent, first, running);
            var job = $"{Home}/.local/lib/agents-toolkit/jobs/agent-{AgentKinds.CommandName(first)}";
            userJob = (await _server.RunAsync($"cat {job}.pid")).Trim();
            await watch.PauseAsync();
            try
            {
                var children = ChildProcesses.Named("ssh");
                _log.Line($"cut: killing this process's ssh during the {first} install: pids " +
                          string.Join(", ", children.Select(child => child.Id)) + $"; the job is pid {userJob}");
                Assert.NotEmpty(children);
                foreach (var child in children)
                {
                    child.Kill();
                    child.Dispose();
                }
            }
            finally
            {
                watch.Resume();
            }
        }

        await running;
        var packages = await _server.RunAsync(
            "cd /run/agents-toolkit-remote/jobs && cat packages.pid packages.status && grep -c '^installing:' packages.log");
        _log.Line("cut: packages job after: " + packages.ReplaceLineEndings(" | "));
        Assert.Equal($"{rootJob}\ndone 0\n1\n", packages);
        // The second follower printed the job's log from its start again.
        Assert.True(Count(setUp, SetupStep.Packages, "dpkg is busy") >= 2, "the packages step was not followed again");
        if (userJob is null) return;

        var job2 = $"{Home}/.local/lib/agents-toolkit/jobs/agent-{AgentKinds.CommandName(_agents[0])}";
        var user = await _server.RunAsync($"cat {job2}.pid {job2}.status && grep -c ' (attempt 1)$' {job2}.log");
        _log.Line("cut: agent job after: " + user.ReplaceLineEndings(" | "));
        Assert.Equal($"{userJob}\ndone 0\n1\n", user);
        Assert.True(Count(setUp, SetupStep.Agent, "(attempt 1)") >= 2, "the agent step was not followed again");
    }

    private async Task WaitForOutputAsync(string setUp, SetupStep step, AgentKind? agent, Task running, string text = "")
    {
        var deadline = DateTime.UtcNow + Patience;
        while (!_backend.Progress.Any(item => item.Run == setUp && item.Step == step && item.Agent == agent &&
                                              item.Output is { } said && said.Contains(text, StringComparison.Ordinal)))
        {
            if (running.IsCompleted) Assert.Fail($"the setup ended before {step} printed: {await (Task<MachineRunOutcome>)running}");
            if (DateTime.UtcNow > deadline) Assert.Fail($"{step} printed nothing within {Patience.TotalMinutes} min");
            await Task.Delay(200);
        }
    }

    private int Count(string run, SetupStep step, string text)
    {
        return _backend.Progress.Count(item => item.Run == run && item.Step == step && item.Output is { } said &&
                                               said.Contains(text, StringComparison.Ordinal));
    }

    /// <summary>The server against its first state: every difference logged, the tray's returned.</summary>
    private async Task<IReadOnlyList<string>> CompareAsync(string when)
    {
        var last = await ServerSnapshot.TakeAsync(_server, _leftOut);
        // The look's own wrapper folder (mktemp in /tmp) is in every snapshot under another name.
        var difference = last.Against(_first).Where(line => !OwnWrapper().IsMatch(line)).ToList();
        var traces = difference.Where(line => RealServerChecks.IsTrayTrace(line, _uids, _packages)).ToList();
        _log.Line($"{when}: {difference.Count} differences, {traces.Count} of them the tray's; versions apt raised: " +
                  string.Join(", ", last.VersionsAgainst(_first)));
        foreach (var line in difference) _log.Line($"  {(traces.Contains(line) ? "TRAY " : "other")} {line}");
        return traces;
    }

    /// <summary>The wrapper's folder of a root look (<c>/tmp/tmp.XXXXXXXXXX</c> and its <c>step.sh</c>).</summary>
    [GeneratedRegex(@"\s/tmp/tmp\.[A-Za-z0-9]+(/step\.sh)?(\s|$)")]
    private static partial Regex OwnWrapper();

    /// <summary>A connector of its own (scratch data folder and host key), as the local backend reaches a stored server.</summary>
    private ServerConnector Connector(ServerMachine machine)
    {
        var user = new SshUserFiles(_local.Combine("relay-home", "config"), _local.Combine("relay-home", "known_hosts"));
        Directory.CreateDirectory(_local.Combine("relay-home"));
        if (!File.Exists(user.Config)) File.WriteAllText(user.Config, "");
        var cli = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "agents-toolkit-cli.exe" : "agents-toolkit-cli");
        var remote = new RemoteService(new AppPaths(_local.Combine("relay-data")), Host.Current, user,
            () => new StoredMachines([machine]), new ProcessCommandRunner(TimeSpan.FromSeconds(30)), cli,
            _local.Combine("relay-instance"), _loggers);
        var scan = remote.ScanHostKeys(_server.Address, _server.Port);
        remote.TrustHostKey(_server.Address, _server.Port, Assert.IsType<HostKey>(scan.Preferred));
        return new ServerConnector(remote, _loggers);
    }
}
