using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Cli.Mcp;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Tests.Mcp;

/// <summary>The MCP server as a client sees it, line by line, in front of a backend on the real channel.</summary>
public sealed class McpServerTests : IAsyncLifetime
{
    private const string Token = "atk_token";

    private readonly TempDir _data = new();
    private readonly ListLogger _logger = new();
    private readonly Pipe _toServer = new();
    private readonly Pipe _fromServer = new();
    private FakeBackend? _backend;
    private StreamReader _answers = null!;
    private StreamWriter _requests = null!;
    private Task _serving = Task.CompletedTask;

    public Task InitializeAsync()
    {
        _backend = new FakeBackend(_data.Path, _data.Path, null);
        var tray = new DesktopTray(_data.Combine(BackendProtocol.InstanceFolder), Token, _logger);
        var server = new McpServer(
            [new OpenSessionTool(tray), new RunHeadlessTool(tray), new HeadlessResultTool(tray), new StopHeadlessTool(tray), new ListTargetsTool(tray)],
            "1.2.3", _logger);
        _serving = server.RunAsync(new StandardStreams(_toServer.Reader.AsStream(), _fromServer.Writer.AsStream()));
        _answers = new StreamReader(_fromServer.Reader.AsStream());
        _requests = new StreamWriter(_toServer.Writer.AsStream()) { AutoFlush = true, NewLine = "\n" };
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _requests.DisposeAsync();
        await _serving.WaitAsync(TimeSpan.FromSeconds(10));
        if (_backend is not null) await _backend.DisposeAsync();
        _data.Dispose();
    }

    [Theory]
    [InlineData("2025-06-18", "2025-06-18")]
    [InlineData("2099-01-01", "2025-11-25")]
    public async Task The_handshake_agrees_on_a_version_it_knows(string asked, string agreed)
    {
        var result = await AskAsync("initialize", new JsonObject { ["protocolVersion"] = asked });

        Assert.Equal(agreed, (string?)result["protocolVersion"]);
        Assert.Equal("agents-toolkit", (string?)result["serverInfo"]!["name"]);
        Assert.NotNull(result["capabilities"]!["tools"]);
    }

    [Fact]
    public async Task A_notification_gets_no_answer_and_a_string_id_comes_back()
    {
        await _requests.WriteLineAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
        await _requests.WriteLineAsync("""{"jsonrpc":"2.0","id":"a-1","method":"ping"}""");

        Assert.Equal("""{"jsonrpc":"2.0","id":"a-1","result":{}}""", await _answers.ReadLineAsync());
    }

    [Fact]
    public async Task The_tools_say_what_they_need()
    {
        var tools = (await AskAsync("tools/list", []))["tools"]!.AsArray();

        Assert.Equal(["open_session", "run_headless", "headless_result", "stop_headless", "list_targets"],
            tools.Select(tool => (string?)tool!["name"]));
        Assert.Equal(["agent", "folder", "prompt"],
            tools[0]!["inputSchema"]!["required"]!.AsArray().Select(name => (string?)name));
        Assert.Contains("NOT sent", (string?)tools[0]!["description"], StringComparison.Ordinal);
        Assert.All(tools, tool => Assert.Contains($"`{tool!["name"]}`", ToolsSkill.Text, StringComparison.Ordinal));
        Assert.Contains($"waits up to {HeadlessText.WaitSeconds} seconds", ToolsSkill.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_session_is_opened_on_the_default_subscription_and_the_log_keeps_no_prompt()
    {
        var (text, failed) = await CallAsync("open_session", Session("codex"));

        Assert.False(failed, text);
        Assert.Contains("waits for the user to send it", text, StringComparison.Ordinal);
        var (request, prompt) = Assert.Single(_backend!.Opened);
        Assert.Equal(new LaunchRequest(_data.Path, "codex", null, AgentKind.Codex), request);
        Assert.Equal("Fix the\nlogin page", prompt);
        Assert.DoesNotContain(_logger.Lines, line => line.Text.Contains("login page", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Each_call_carries_the_token_which_neither_the_answer_nor_the_log_names()
    {
        var (opened, _) = await CallAsync("open_session", Session("codex"));
        var (ran, _) = await CallAsync("run_headless", Session("codex"));

        Assert.Equal([(Token, false), (Token, false)], _backend!.Rights);
        Assert.DoesNotContain(Token, opened + ran, StringComparison.Ordinal);
        Assert.DoesNotContain(_logger.Lines, line => line.Text.Contains(Token, StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_agent_that_may_send_says_so_and_is_told_that_the_prompt_was_sent()
    {
        var tool = new OpenSessionTool(new DesktopTray(_data.Combine(BackendProtocol.InstanceFolder), Token, _logger),
            maySend: true);
        _backend!.OpenAnswer = new OpenedSession(new LaunchOutcome.Started("a"), PromptOutcome.Sent);
        var arguments = Session("codex");
        arguments["send"] = true;

        var text = await tool.CallAsync(new RpcParams(JsonSerializer.SerializeToElement(arguments)),
            CancellationToken.None);

        Assert.Contains("The prompt was sent", text, StringComparison.Ordinal);
        Assert.Equal([(Token, true)], _backend.Rights);
        Assert.NotNull(tool.InputSchema["properties"]!["send"]);
        Assert.Null(new OpenSessionTool(new DesktopTray("", "", _logger)).InputSchema["properties"]!["send"]);
    }

    [Fact]
    public async Task A_subscription_goes_by_its_name_too_and_an_unknown_one_is_told_with_those_there_are()
    {
        Assert.False((await CallAsync("open_session", Session("claude", "MAIN"))).Failed);

        var (text, failed) = await CallAsync("open_session", Session("claude", "work"));

        Assert.True(failed);
        Assert.Equal("Claude has no subscription \"work\". There are: main.", text);
        Assert.Single(_backend!.Opened);
    }

    [Theory]
    [InlineData(PromptOutcome.Waiting, "do not open the session again")]
    [InlineData(PromptOutcome.NotTyped, "Give the user the prompt")]
    [InlineData(PromptOutcome.Unsupported, "cannot do that on this system")]
    public async Task The_answer_says_what_to_do_when_the_prompt_is_not_there(PromptOutcome outcome, string part)
    {
        _backend!.OpenAnswer = new OpenedSession(new LaunchOutcome.Started("a"), outcome);

        var (text, failed) = await CallAsync("open_session", Session("claude"));

        Assert.False(failed);
        Assert.Contains(part, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_launch_that_did_not_start_is_an_error_with_its_reason()
    {
        _backend!.OpenAnswer = new OpenedSession(new LaunchOutcome.AgentNotFound(AgentKind.Codex, "codex"));

        var (text, failed) = await CallAsync("open_session", Session("codex"));

        Assert.True(failed);
        Assert.Contains("codex is not installed", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"agent":"claude","folder":"relative","prompt":"x"}""", "full path")]
    [InlineData("""{"agent":"claude","folder":"/p"}""", "prompt")]
    [InlineData("""{"agent":"emacs","folder":"/p","prompt":"x"}""", "agent")]
    public async Task Bad_arguments_are_told_to_the_model(string arguments, string part)
    {
        var (text, failed) = await CallAsync("open_session", JsonNode.Parse(arguments)!.AsObject());

        Assert.True(failed);
        Assert.Contains(part, text, StringComparison.Ordinal);
        Assert.Empty(_backend!.Opened);
    }

    [Fact]
    public async Task A_headless_run_that_goes_on_gives_its_id_and_then_its_answer()
    {
        var (started, _) = await CallAsync("run_headless", Session("codex"));
        _backend!.HeadlessAnswer = _backend.HeadlessAnswer with
        {
            State = HeadlessState.Done, Answer = "It is the cache.", SessionId = "s-1"
        };
        var (ended, failed) = await CallAsync("headless_result", new JsonObject { ["run"] = _backend.HeadlessAnswer.Id });

        Assert.Contains($"Run {_backend.HeadlessAnswer.Id} (Codex) is still working", started, StringComparison.Ordinal);
        Assert.False(failed);
        Assert.EndsWith("Its session is s-1. Its answer:\n\nIt is the cache.", ended, StringComparison.Ordinal);
        Assert.StartsWith("launch.runHeadless Fix the", _backend.HeadlessCalls.First(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_headless_run_without_an_answer_is_an_error()
    {
        _backend!.HeadlessAnswer = _backend.HeadlessAnswer with { State = HeadlessState.Failed, Error = "Not signed in." };

        var (text, failed) = await CallAsync("run_headless", Session("codex"));

        Assert.True(failed);
        Assert.Contains("gave no answer: Not signed in.", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_targets_name_each_agent_s_default_and_configurations()
    {
        var (text, failed) = await CallAsync("list_targets", []);

        Assert.False(failed, text);
        var agents = JsonNode.Parse(text)!["agents"]!.AsArray();
        Assert.Equal(["claude", "codex", "antigravity"], agents.Select(agent => (string?)agent!["agent"]));
        Assert.Equal("main", (string?)agents[0]!["default_subscription"]);
    }

    [Fact]
    public async Task Without_the_tray_the_model_is_told_to_ask_for_it()
    {
        await _backend!.DisposeAsync();
        _backend = null;

        var (text, failed) = await CallAsync("list_targets", []);

        Assert.True(failed);
        Assert.Contains("not running", text, StringComparison.Ordinal);
    }

    private JsonObject Session(string agent, string? subscription = null)
    {
        var arguments = new JsonObject
            { ["agent"] = agent, ["folder"] = _data.Path, ["prompt"] = "Fix the\nlogin page" };
        if (subscription is not null) arguments["subscription"] = subscription;
        return arguments;
    }

    private async Task<(string Text, bool Failed)> CallAsync(string tool, JsonObject arguments)
    {
        var result = await AskAsync("tools/call", new JsonObject { ["name"] = tool, ["arguments"] = arguments });
        return ((string)result["content"]![0]!["text"]!, (bool)result["isError"]!);
    }

    private async Task<JsonNode> AskAsync(string method, JsonObject parameters)
    {
        var request = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 7, ["method"] = method, ["params"] = parameters };
        await _requests.WriteLineAsync(request.ToJsonString());
        var answer = await _answers.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15));
        return JsonNode.Parse(answer!)!["result"] ?? throw new InvalidOperationException(answer);
    }
}
