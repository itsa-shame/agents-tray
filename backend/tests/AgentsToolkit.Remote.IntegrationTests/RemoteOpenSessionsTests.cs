using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using Xunit.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Step 8 of docs/open-session/PLAN.md on a real sshd and tmux, with a stand-in that keeps what its terminal typed: a
///     session an agent here opens on the server (its prompt pasted there and not sent, a terminal here attached), an agent
///     run there without a terminal, and what an agent on the server reaches through its own MCP server: that server, and
///     no window here.
/// </summary>
[Trait("Needs", "Docker")]
[SupportedOSPlatform("windows")]
public sealed class RemoteOpenSessionsTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private const string Home = AgentStandIns.Home;
    private const string Cli = Home + "/.local/lib/agents-toolkit/current/agents-toolkit-cli";
    private const string Escape = "\u001b";

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);
    private static readonly SessionsQuery Quick = new(false, 0, 0);

    /// <summary>Claude Code, played: a session whose input shows and keeps every byte; --print answers with its prompt and folder.</summary>
    private const string Claude =
        """
        #!/bin/sh
        case "$*" in
          *--version*) echo "2.1.2 (Claude Code)" ;;
          *--print*)
            prompt=$(cat)
            [ "$prompt" = WAIT ] && sleep 60
            printf '{"type":"result","session_id":"s-1","result":"%s in %s"}\n' "$prompt" "$PWD" ;;
          *)
            file="$HOME/.claude/sessions/$$.json"
            mkdir -p "$HOME/.claude/sessions"
            printf '{"pid":%s,"sessionId":"%s","cwd":"%s","startedAt":%s,"status":"idle"}' "$$" \
              "$(cat /proc/sys/kernel/random/uuid)" "$PWD" "$(date +%s%3N)" > "$file"
            trap 'rm -f "$file"; exit 143' TERM HUP
            stty -icanon -echo
            printf '> '
            tee "$HOME/typed-$$" ;;
        esac
        """;

    [Fact]
    public async Task Agents_open_sessions_on_a_server_and_one_there_stays_there()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync("ubuntu:26.04", password, SudoKind.Classic, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        await driver.TrustHostKeyAsync();
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        var machine = (await driver.SetUpAsync(probe.Session!, "Test server")).Machine!;
        await UntilAsync(async () => (await backend.Client.Machines.ListAsync())
            .Any(m => m.Id == machine.Id && m.Connection?.IsConnected == true));
        await AgentStandIns.InstallAsync(server);
        var script = Claude.ReplaceLineEndings("\n").Replace("'", "'\\''", StringComparison.Ordinal);
        await server.RunAsync($"printf '%s\\n' '{script}' > {Home}/.local/share/claude/versions/2.1.2");
        var folder = Directory.CreateDirectory(local.Combine("Projects", "site")).FullName;
        var sessions = new SessionDriver(backend, server, machine, folder, output);

        await NothingIsAllowedYetAsync(backend, sessions);
        await backend.Client.Settings.ApplyAsync(Allow(backend, new AgentSessions(true, true)));
        // The setting alone does not reach the server: the user lets it have that first.
        await Task.Delay(TimeSpan.FromSeconds(3));
        Assert.DoesNotContain("agents-toolkit", await EntryAsync(server), StringComparison.Ordinal);
        backend.Access.Give(machine.Id, "test", ServerAccessAnswer.Nothing with { AgentSessions = true });
        await UntilAsync(async () => (await EntryAsync(server)).Contains("--server", StringComparison.Ordinal));
        var copy = await MapAsync(backend, sessions);

        await ASessionOfAnAgentHereAsync(backend, server, sessions);
        await ARunWithoutATerminalAsync(backend, sessions, machine, copy);
        await AnAgentOnTheServerAsync(backend, server, sessions, copy);

        await backend.Client.Settings.ApplyAsync(Allow(backend, AgentSessions.None));
        await UntilAsync(async () => !(await EntryAsync(server)).Contains("agents-toolkit", StringComparison.Ordinal));
        Assert.Contains("has not allowed", await ToolAsync(server, "open_session", copy, "x"), StringComparison.Ordinal);
    }

    private static async Task NothingIsAllowedYetAsync(TestBackend backend, SessionDriver sessions)
    {
        var refused = await Assert.ThrowsAsync<BackendException>(() =>
            backend.Client.Launch.OpenSessionAsync(sessions.Request, "Fix it"));

        Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
    }

    /// <summary>The folder's copy made as a client confirms it; before that nothing opens.</summary>
    private static async Task<string> MapAsync(TestBackend backend, SessionDriver sessions)
    {
        var refused = await backend.Client.Launch.OpenSessionAsync(sessions.Request, "Fix it");
        var review = Assert.IsType<LaunchOutcome.FolderNotMapped>(refused.Launch).Review;
        var answers = new FolderAnswers(review.Ignores, review.Crlf is null ? LineEndingChoice.None : LineEndingChoice.Crlf);
        Assert.IsType<FolderMapOutcome.Mapped>(
            await backend.Client.Folders.MapAsync(review.MachineId, review.LocalFolder, answers));
        return (await backend.Client.Folders.ListAsync()).Single().ServerFolder;
    }

    private async Task ASessionOfAnAgentHereAsync(TestBackend backend, SetupServer server, SessionDriver sessions)
    {
        var terminals = backend.Terminals.Count;
        var watch = Stopwatch.StartNew();

        var opened = await backend.Client.Launch.OpenSessionAsync(sessions.Request, "Fix the login\npage: \"тест\"");

        output.WriteLine($"opened from here: {opened} after {watch.ElapsedMilliseconds} ms");
        var launch = Assert.IsType<LaunchOutcome.Started>(opened.Launch).LaunchId!;
        Assert.Equal(PromptOutcome.Typed, opened.Prompt);
        Assert.Contains(launch, Assert.Single(backend.Terminals.Skip(terminals)).Arguments);
        var session = await sessions.UntilAsync(launch, s => s.IsDetached, Wait);
        // One paste, as it was given, and no Enter after it (the stand-in leaves the terminal to turn \r into \n).
        Assert.Equal($"{Escape}[200~Fix the login\npage: \"тест\"{Escape}[201~",
            await server.RunAsync($"cat {Home}/typed-{session.Pid}"));
        Assert.True(await sessions.TmuxHasAsync(launch));
    }

    private static async Task ARunWithoutATerminalAsync(TestBackend backend, SessionDriver sessions, ServerMachine machine,
        string copy)
    {
        var launch = backend.Client.Launch;
        var run = await launch.RunHeadlessAsync(sessions.Request, "PING", 0);
        var ended = await launch.HeadlessRunAsync(run.Id, 30);
        Assert.Equal((HeadlessState.Done, "PING in " + copy), (ended.State, ended.Answer));

        var waiting = await launch.RunHeadlessAsync(sessions.Request, "WAIT", 0);
        ActiveSession? row = null;
        await UntilAsync(async () =>
            (row = (await backend.Client.Sessions.ScanAsync(Quick)).Sessions.FirstOrDefault(s => s.IsHeadless)) is not null);
        Assert.Equal((machine.Id, "WAIT", copy), (row!.MachineId, row.Title, row.Cwd));
        Assert.IsType<SessionStopOutcome.Stopped>(await backend.Client.Sessions.StopAsync(SessionStop.Of(row)));
        Assert.Equal(HeadlessState.Stopped, (await launch.HeadlessRunAsync(waiting.Id, 10)).State);
    }

    /// <summary>The server's MCP server, as an agent there starts it: its session waits there, and nothing opens here.</summary>
    private async Task AnAgentOnTheServerAsync(TestBackend backend, SetupServer server, SessionDriver sessions, string copy)
    {
        var terminals = backend.Terminals.Count;
        var before = (await backend.Client.Sessions.ScanAsync(Quick)).Sessions.Select(s => s.Launch).ToHashSet();

        var answer = await ToolAsync(server, "open_session", copy, "Look at the logs");

        output.WriteLine("an agent on the server: " + answer);
        Assert.Contains("Opened Claude (subscription Main) in " + copy, answer, StringComparison.Ordinal);
        Assert.Contains("No terminal shows it yet", answer, StringComparison.Ordinal);
        ActiveSession? opened = null;
        await UntilAsync(async () => (opened = (await backend.Client.Sessions.ScanAsync(Quick)).Sessions
            .FirstOrDefault(s => s.IsDetached && !before.Contains(s.Launch))) is not null);
        Assert.Contains("Look at the logs", await sessions.ScreenAsync(opened!.Launch!), StringComparison.Ordinal);
        Assert.Contains("PONG in " + copy, await ToolAsync(server, "run_headless", copy, "PONG"), StringComparison.Ordinal);
        Assert.Equal(terminals, backend.Terminals.Count);
    }

    /// <summary>One call of a tool through the CLI's <c>mcp</c> on the server; its text.</summary>
    private static async Task<string> ToolAsync(SetupServer server, string tool, string folder, string prompt)
    {
        var call = new JsonObject
        {
            ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call",
            ["params"] = new JsonObject
            {
                ["name"] = tool,
                ["arguments"] = new JsonObject { ["agent"] = "claude", ["folder"] = folder, ["prompt"] = prompt }
            }
        }.ToJsonString();
        // The input stays open until the answer came: the server ends with it.
        var said = await AgentStandIns.AsServiceUserAsync(server,
            $"rm -f mcp.in mcp.out; mkfifo mcp.in; {Cli} mcp --server --open-session --headless < mcp.in > mcp.out & " +
            $"exec 3> mcp.in; printf \"%s\\n\" '{call}' >&3; " +
            "i=0; while [ ! -s mcp.out ] && [ $i -lt 300 ]; do sleep 0.2; i=$((i+1)); done; exec 3>&-; wait; cat mcp.out");
        return (string)JsonNode.Parse(said.Trim())!["result"]!["content"]![0]!["text"]!;
    }

    private static Task<string> EntryAsync(SetupServer server)
    {
        return server.RunAsync($"cat {Home}/.claude.json {Home}/.claude/.claude.json 2>/dev/null || true");
    }

    private static SettingsDraft Allow(TestBackend backend, AgentSessions allowed)
    {
        return new SettingsDraft { AgentSessions = allowed };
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
