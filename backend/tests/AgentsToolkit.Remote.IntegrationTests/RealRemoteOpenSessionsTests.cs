using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Launch;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Step 8 of docs/open-session/PLAN.md with the real Codex on a real machine, named by <see cref="RealServer" />'s
///     variables and <see cref="LoginFileVariable" /> (without them the test does nothing): a prompt typed into its input
///     and not sent, a run without a terminal answered, both asked for by an agent on the server too. It spends two short
///     requests of that login. Cleaned fully at the end, the copied login included.
/// </summary>
[Trait("Needs", "Server")]
[Collection(ServerCollection.Name)]
[SupportedOSPlatform("windows")]
public sealed class RealRemoteOpenSessionsTests(ServerPackage package, ITestOutputHelper output)
{
    /// <summary>The path, on the server, of a signed-in Codex's <c>auth.json</c>, copied for the service user.</summary>
    public const string LoginFileVariable = "AGENTS_TOOLKIT_TEST_SERVER_CODEX_LOGIN";

    private const string Home = AgentStandIns.Home;
    private const string Cli = Home + "/.local/lib/agents-toolkit/current/agents-toolkit-cli";
    private const string Prompt = "List the three largest files here.\nChange nothing: \"тест\".";

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task Codex_gets_prompts_and_runs_without_a_terminal_on_a_server()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var log = RunLog.Open(output);
        using var loggers = OutputLoggers.For(log.AsOutput());
        using var server = RealServer.FromEnvironment(loggers.CreateLogger<RealRemoteOpenSessionsTests>());
        if (server is null || Environment.GetEnvironmentVariable(LoginFileVariable) is not { Length: > 0 } login)
        {
            output.WriteLine($"{RealServer.AddressVariable}, {LoginFileVariable} and the others name no server: nothing to do.");
            return;
        }

        using var local = new TempDir();
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var run = await RealRun.StartAsync(server, backend, local, loggers, log, [AgentKind.Codex]);
        var (key, probe) = await log.StageAsync("host key, key, probe", run.ProbeAsync);
        var machine = await log.StageAsync("setUp with Codex", () => run.SetUpAsync(probe, key, false));
        try
        {
            await run.MergedAsync(machine);
            await server.RunAsync($"install -d -o agents-toolkit -g agents-toolkit -m 700 {Home}/.codex && " +
                                  $"install -o agents-toolkit -g agents-toolkit -m 600 '{login}' {Home}/.codex/auth.json");
            backend.Access.Give(machine.Id, "test", ServerAccessAnswer.Nothing with { AgentSessions = true });
            var token = await TestTokens.GiveAsync(backend, new AgentSessions(true, true));
            var folder = Directory.CreateDirectory(local.Combine("Projects", "site")).FullName;
            var sessions = new SessionDriver(backend, server, machine, folder, log.AsOutput());
            var request = new LaunchRequest(folder, AccountsState.MainIdOf(AgentKind.Codex), null, AgentKind.Codex)
                { MachineId = machine.Id };
            var copy = await log.StageAsync("folder mapped", () => MapAsync(backend, request, token));

            await log.StageAsync("a prompt from here", async () =>
            {
                var opening = backend.Client.Launch.OpenSessionAsync(request, Prompt, token, false);
                await AnswerQuestionsAsync(server, opening, log);
                await ShownAndNotSentAsync(sessions, await opening, log);
            });
            await log.StageAsync("a run without a terminal from here", async () =>
            {
                var started = await backend.Client.Launch.RunHeadlessAsync(request, "Reply with the single word PONG.", token, 0);
                var ended = await backend.Client.Launch.HeadlessRunAsync(started.Id, 60);
                log.Line($"  {ended.State}: {ended.Answer ?? ended.Error}");
                Assert.Equal(HeadlessState.Done, ended.State);
                Assert.Contains("PONG", ended.Answer, StringComparison.Ordinal);
            });
            await log.StageAsync("an agent on the server", async () =>
            {
                var terminals = backend.Terminals.Count;
                Assert.Contains("PONG", await ToolAsync(server, "run_headless", copy, "Reply with the single word PONG.", log),
                    StringComparison.Ordinal);
                Assert.Contains("waits for the user to send it", await ToolAsync(server, "open_session", copy, Prompt, log),
                    StringComparison.Ordinal);
                Assert.Equal(terminals, backend.Terminals.Count);
            });
        }
        finally
        {
            await log.StageAsync("full clean through the helper", () => run.FullCleanThroughHelperAsync(machine, key));
        }
    }

    private static async Task<string> MapAsync(TestBackend backend, LaunchRequest request, string token)
    {
        var refused = await backend.Client.Launch.OpenSessionAsync(request, Prompt, token, false);
        var review = Assert.IsType<LaunchOutcome.FolderNotMapped>(refused.Launch).Review;
        var answers = new FolderAnswers(review.Ignores, review.Crlf is null ? LineEndingChoice.None : LineEndingChoice.Crlf);
        Assert.IsType<FolderMapOutcome.Mapped>(
            await backend.Client.Folders.MapAsync(review.MachineId, review.LocalFolder, answers));
        return (await backend.Client.Folders.ListAsync()).Single().ServerFolder;
    }

    /// <summary>Codex asks whether to trust a new folder before its input: the first choice, as a person would press.</summary>
    private static async Task AnswerQuestionsAsync(RealServer server, Task opening, RunLog log)
    {
        while (!opening.IsCompleted)
        {
            var screen = await server.RunAsync($"runuser -u agents-toolkit -- tmux -S {SessionDriver.Socket} capture-pane -p 2>/dev/null || true");
            if (screen.Contains("trust", StringComparison.OrdinalIgnoreCase) && !screen.Contains("largest", StringComparison.Ordinal))
            {
                log.Line("  the folder's question answered:\n" + screen.TrimEnd());
                await server.RunAsync($"runuser -u agents-toolkit -- tmux -S {SessionDriver.Socket} send-keys Enter");
            }

            await Task.WhenAny(opening, Task.Delay(1000));
        }
    }

    private static async Task ShownAndNotSentAsync(SessionDriver sessions, OpenedSession opened, RunLog log)
    {
        log.Line($"  {opened}");
        Assert.Equal(PromptOutcome.Typed, opened.Prompt);
        var launch = Assert.IsType<LaunchOutcome.Started>(opened.Launch).LaunchId!;
        await Task.Delay(TimeSpan.FromSeconds(5));
        var screen = await sessions.ScreenAsync(launch);
        log.Line("  the screen 5 s later:\n" + screen.TrimEnd());
        Assert.Contains("List the three largest files here.", screen, StringComparison.Ordinal);
        Assert.Contains("Change nothing: \"тест\".", screen, StringComparison.Ordinal);
        Assert.DoesNotContain("esc to interrupt", screen, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>One call of a tool through the CLI's <c>mcp</c> as the service user; its text.</summary>
    private static async Task<string> ToolAsync(RealServer server, string tool, string folder, string prompt, RunLog log)
    {
        var call = new JsonObject
        {
            ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call",
            ["params"] = new JsonObject
            {
                ["name"] = tool,
                ["arguments"] = new JsonObject { ["agent"] = "codex", ["folder"] = folder, ["prompt"] = prompt }
            }
        }.ToJsonString();
        var encoded = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(call + "\n"));
        var said = await server.RunAsync(
            $"cd {Home} && runuser -u agents-toolkit -- env HOME={Home} PATH={Home}/.local/bin:/usr/bin:/bin sh -c '" +
            $"rm -f mcp.in mcp.out; mkfifo mcp.in; {Cli} mcp --server --open-session --headless < mcp.in > mcp.out & " +
            $"exec 3> mcp.in; echo {encoded} | base64 -d >&3; " +
            "i=0; while [ ! -s mcp.out ] && [ $i -lt 450 ]; do sleep 0.2; i=$((i+1)); done; exec 3>&-; wait; cat mcp.out; rm -f mcp.in mcp.out'");
        var text = (string)JsonNode.Parse(said.Trim())!["result"]!["content"]![0]!["text"]!;
        log.Line($"  {tool}: {text}");
        return text;
    }
}
