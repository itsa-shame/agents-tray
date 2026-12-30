using System.Text.RegularExpressions;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Machines;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     R4's stages of <see cref="RealRemoteAgentsTests" /> on a real machine: the server's data through the local backend,
///     CLI Control with the vendors' real CLIs (installs, the server's own version lists, a real switch, a freeze), and the
///     terminals of the sign-ins up to where a person has to act: what they show is logged, then they
///     are ended. Nothing signs in anywhere.
/// </summary>
internal sealed partial class RealRun
{
    /// <summary>How long a sign-in's terminal runs before the test ends it (a person would act there).</summary>
    private static readonly TimeSpan UpToAPerson = TimeSpan.FromSeconds(25);

    /// <summary>Connected, the server's subscriptions merged, its status lines naming its CLI.</summary>
    public async Task MergedAsync(ServerMachine machine)
    {
        await UntilAsync(async () =>
            (await _backend.Client.Machines.ListAsync()).Single(m => m.Id == machine.Id).Connection?.IsConnected == true);
        await UntilAsync(() => Task.FromResult(
            _backend.Client.State.Accounts.Find(machine.Id, AccountsState.MainId) is not null));
        _log.Line("merged: " + string.Join(", ", _backend.Client.State.Accounts.Accounts.Select(account => account.Key)));
        // A file without a last newline would run into the wrapper's exit line: echo ends it.
        var claude = await _server.RunAsync($"cat {Home}/.claude/settings.json; echo");
        _log.Line("claude settings: " + claude.ReplaceLineEndings(" "));
        Assert.Contains($"{Home}/.local/lib/agents-toolkit/current/agents-toolkit-cli", claude, StringComparison.Ordinal);
        var agy = await _server.RunAsync($"cat {Home}/.gemini/antigravity-cli/settings.json 2>/dev/null; echo");
        _log.Line("antigravity settings: " + agy.ReplaceLineEndings(" "));
    }

    /// <summary>The installs and version lists of the server's backend, a real switch of Claude, a freeze of the Antigravity CLI.</summary>
    public async Task CliControlAsync(ServerMachine machine)
    {
        var snapshot = await _backend.Client.Installations.SnapshotAsync(machine.Id);
        foreach (var installs in snapshot.Installs)
            _log.Line($"{installs.Agent}: on PATH {installs.OnPath ?? "-"}; " + string.Join("; ",
                installs.Installs.Select(install => $"{install.Method} {install.Version} {install.Executable}")));
        Assert.All(snapshot.Installs, installs => Assert.Equal(machine.Id, installs.MachineId));
        foreach (var agent in _agents) Assert.False(snapshot.For(agent).IsEmpty, $"{agent} is not listed");
        if (snapshot.For(AgentKind.Codex).OnPath is { } codex)
            Assert.StartsWith($"{Home}/.local/bin/", codex, StringComparison.Ordinal);

        var feed = await _backend.Client.Installations.FeedAsync(machine.Id, AgentKind.Claude, false);
        _log.Line($"claude's versions from the server: {string.Join(", ", feed.List.Versions.Take(6))} (stable {feed.List.Stable})");
        var claude = snapshot.For(AgentKind.Claude).Default!;
        var target = feed.List.Versions.First(version => version != claude.Version);
        var switched = await TerminalAsync(() => _backend.Client.Launch.SwitchAsync(claude, target), TimeSpan.FromMinutes(5));
        var after = (await _backend.Client.Installations.ScanAsync(machine.Id, AgentKind.Claude)).Default!;
        _log.Line($"switched {claude.Version} -> {target}: now {after.Version}; the terminal's last lines: " + Tail(switched));
        Assert.Equal(target, after.Version);

        var frozen = await _backend.Client.Installations.SetFreezeAsync(machine.Id, AgentKind.Antigravity, true);
        Assert.Equal(machine.Id, frozen.MachineId);
        Assert.True((await _backend.Client.Installations.SnapshotAsync(machine.Id)).FreezeOf(AgentKind.Antigravity).IsFrozen);
        _log.Line("freeze file: " + (await _server.RunAsync(
            $"cat {Home}/.config/environment.d/agents-tray.conf; echo")).Trim());
    }

    /// <summary>The sign-ins of Claude Code, Codex and the Antigravity CLI in their terminals, ended where a person would act.</summary>
    public async Task TerminalsUpToAPersonAsync(ServerMachine machine)
    {
        var claude = await TerminalAsync(() => _backend.Client.Launch.LaunchAsync(
            new LaunchRequest(Home, AccountsState.MainId, null, AgentKind.Claude, true) { MachineId = machine.Id }),
            UpToAPerson);
        _log.Line("claude's sign-in showed: " + Tail(claude));
        Assert.Contains("https://", claude, StringComparison.Ordinal);

        var codex = await TerminalAsync(() => _backend.Client.Launch.LaunchAsync(
            new LaunchRequest(Home, AccountsState.CodexMainId, null, AgentKind.Codex, true) { MachineId = machine.Id }),
            UpToAPerson);
        _log.Line("codex's sign-in showed: " + Tail(codex));
        Assert.Contains("https://", codex, StringComparison.Ordinal);

        var before = _backend.Terminals.Count;
        var agy = await TerminalAsync(() => _backend.Client.Launch.LaunchAsync(
            new LaunchRequest(Home, AccountsState.AntigravityMainId, null, AgentKind.Antigravity, true)
                { MachineId = machine.Id }), UpToAPerson);
        _log.Line("antigravity's sign-in showed: " + Tail(agy));
        Assert.Contains("AGY_CLI_DISABLE_AUTO_UPDATE=true", string.Join(' ', _backend.Terminals[before].Arguments),
            StringComparison.Ordinal);
        Assert.Contains($"PATH={Home}/.local/bin:", string.Join(' ', _backend.Terminals[before].Arguments),
            StringComparison.Ordinal);

        var left = await _server.RunAsync("pgrep -u agents-toolkit -a 'claude|codex|agy' || true");
        _log.Line("left running after the terminals ended: " + (left.Trim().Length == 0 ? "nothing" : left.ReplaceLineEndings(" | ")));
    }

    /// <summary>A terminal the backend opens for the server (recorded, never shown), run through ssh with a terminal there.</summary>
    private async Task<string> TerminalAsync(Func<Task<LaunchOutcome>> open, TimeSpan limit)
    {
        var before = _backend.Terminals.Count;
        Assert.IsType<LaunchOutcome.Started>(await open());
        var terminal = Assert.Single(_backend.Terminals.Skip(before));
        _log.Line("terminal: " + string.Join(' ', ServerTerminal.SshOf(terminal).Arguments));
        return await ServerTerminal.RunAsync(terminal, limit);
    }

    /// <summary>The last lines a terminal showed, without its escape sequences, on one line.</summary>
    private static string Tail(string text)
    {
        var plain = Escapes().Replace(text, "");
        var lines = plain.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).TakeLast(12);
        return string.Join(" | ", lines);
    }

    private static async Task UntilAsync(Func<Task<bool>> condition)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!await condition())
        {
            if (watch.Elapsed > TimeSpan.FromMinutes(2)) throw new TimeoutException("the condition did not come true");

            await Task.Delay(500);
        }
    }

    [GeneratedRegex(@"\x1b\[[0-9;?]*[ -/]*[@-~]|\x1b\][^\x07]*\x07|\r")]
    private static partial Regex Escapes();
}
