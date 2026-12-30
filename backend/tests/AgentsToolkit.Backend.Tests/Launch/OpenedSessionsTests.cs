using System.Collections.Concurrent;
using System.Text.Json;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Launch.Run;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Launch;

/// <summary>The prompt of a session an agent opened, from the launch to a runner on a real channel.</summary>
public sealed class OpenedSessionsTests : IAsyncLifetime
{
    private const string Prompt = "Fix the login page";

    private static readonly OpenedSessionTimes Times = new()
    {
        Answer = TimeSpan.FromSeconds(20), Open = TimeSpan.FromSeconds(30), Try = TimeSpan.FromSeconds(20),
        BetweenTries = TimeSpan.FromMilliseconds(10)
    };

    private readonly ConcurrentQueue<(string Text, bool SecondUnfolds)> _typed = new();
    private readonly ConcurrentQueue<bool> _send = new();
    private readonly List<RpcConnection> _connections = [];
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "at-open-" + Guid.NewGuid().ToString("N")[..8]);
    private OpenedSessions _sessions;

    public OpenedSessionsTests()
    {
        _sessions = Make(Times);
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        foreach (var connection in _connections) await connection.DisposeAsync();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task The_prompt_goes_to_the_runner_of_its_own_launch()
    {
        var opened = await OpenOnAsync(Request(), Prompt, async request =>
        {
            _sessions.RunnerAttached(await RunnerAsync(null, RunnerTyping.Typed));
            _sessions.RunnerAttached(await RunnerAsync("0123456789abcdef0123456789abcdef", RunnerTyping.Typed));
            Assert.Empty(_typed);
            _sessions.RunnerAttached(await RunnerAsync(request.Ticket, RunnerTyping.Typed));
            return new LaunchOutcome.Started("a");
        });

        Assert.Equal(new OpenedSession(new LaunchOutcome.Started("a"), PromptOutcome.Typed), opened);
        Assert.Equal([(Prompt, true)], _typed);
    }

    [Fact]
    public async Task A_prompt_to_send_is_asked_for_at_every_attempt_and_told_as_sent()
    {
        var opened = await _sessions.OpenAsync(Request(), Prompt, true, async request =>
        {
            _sessions.RunnerAttached(await RunnerAsync(request.Ticket, RunnerTyping.Ignored, RunnerTyping.Sent));
            return new LaunchOutcome.Started("a");
        });

        Assert.Equal(PromptOutcome.Sent, await _sessions.PromptAsync(opened.Ticket!));
        Assert.Equal([true, true], _send);
    }

    [Fact]
    public async Task An_attempt_that_came_too_early_is_made_again()
    {
        var opened = await OpenAsync(Prompt, AgentKind.Codex, RunnerTyping.NotReady, RunnerTyping.Ignored,
            RunnerTyping.Typed);

        Assert.Equal(PromptOutcome.Typed, opened.Prompt);
        Assert.Equal(3, _typed.Count);
        Assert.All(_typed, typed => Assert.Equal((Prompt, false), typed));
    }

    [Fact]
    public async Task A_paste_the_agent_may_still_read_is_not_repeated()
    {
        var opened = await OpenAsync(Prompt, AgentKind.Claude, RunnerTyping.Unread, RunnerTyping.Typed);

        Assert.Equal(PromptOutcome.NotTyped, opened.Prompt);
        Assert.Single(_typed);
    }

    [Fact]
    public async Task A_question_that_stays_open_ends_the_attempts_in_time()
    {
        _sessions = Make(Times with { Try = TimeSpan.FromMilliseconds(100) });

        Assert.Equal(PromptOutcome.NotTyped, (await OpenAsync(Prompt, AgentKind.Claude, RunnerTyping.Ignored)).Prompt);
    }

    [Fact]
    public async Task A_session_that_does_not_open_answers_waiting()
    {
        _sessions = Make(Times with { Answer = TimeSpan.FromMilliseconds(50) });

        var opened = await OpenOnAsync(Request(), Prompt, Started);

        Assert.Equal(PromptOutcome.Waiting, opened.Prompt);
    }

    [Fact]
    public async Task A_session_that_opens_too_late_gets_no_prompt()
    {
        _sessions = Make(Times with { Open = TimeSpan.FromMilliseconds(50) });
        string? ticket = null;

        var opened = await OpenOnAsync(Request(), Prompt, request =>
        {
            ticket = request.Ticket;
            return Started(request);
        });
        _sessions.RunnerAttached(await RunnerAsync(ticket, RunnerTyping.Typed));
        await Task.Delay(200);

        Assert.Equal(PromptOutcome.NotOpened, opened.Prompt);
        Assert.Empty(_typed);
    }

    [Fact]
    public async Task A_runner_that_cannot_type_is_not_asked()
    {
        var opened = await OpenOnAsync(Request(), Prompt, async request =>
        {
            _sessions.RunnerAttached(await RunnerAsync(request.Ticket, [RunnerProtocol.CanStop], RunnerTyping.Typed));
            return new LaunchOutcome.Started();
        });

        Assert.Equal(PromptOutcome.Unsupported, opened.Prompt);
        Assert.Empty(_typed);
    }

    [Fact]
    public async Task A_prompt_the_input_would_fold_goes_to_a_file()
    {
        var prompt = new string('я', 1001);

        var opened = await OpenAsync(prompt, AgentKind.Codex, RunnerTyping.Typed);

        Assert.Equal(prompt, await File.ReadAllTextAsync(opened.PromptFile!));
        Assert.Equal($"Carry out the task in the file {opened.PromptFile}", Assert.Single(_typed).Text);
    }

    [Fact]
    public async Task A_launch_that_did_not_start_leaves_nothing_and_does_not_count()
    {
        for (var i = 0; i <= OpenedSessions.MaxSessions; i++)
        {
            var opened = await OpenOnAsync(Request(AgentKind.Codex), new string('x', 2000),
                _ => Task.FromResult<LaunchOutcome>(new LaunchOutcome.FolderMissing("/gone")));
            Assert.Equal(new OpenedSession(new LaunchOutcome.FolderMissing("/gone")), opened);
        }

        Assert.Empty(Directory.GetFiles(_folder, "*.md", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Agents_open_only_so_many_sessions_in_a_while()
    {
        _sessions = Make(Times with { Answer = TimeSpan.FromMilliseconds(1) });
        for (var i = 0; i < OpenedSessions.MaxSessions; i++) await OpenOnAsync(Request(), Prompt, Started);

        var error = await Assert.ThrowsAsync<BackendException>(() => OpenOnAsync(Request(), Prompt, Started));

        Assert.Equal(BackendErrorCode.Failed, error.Code);
        Assert.Contains("Ask the user", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n ")]
    public async Task An_empty_prompt_starts_nothing(string prompt)
    {
        var error = await Assert.ThrowsAsync<BackendException>(() => OpenOnAsync(Request(), prompt,
            _ => throw new InvalidOperationException("launched")));

        Assert.Equal(BackendErrorCode.InvalidArgument, error.Code);
    }

    [Fact]
    public async Task A_prompt_that_did_not_get_in_is_told_whole_and_one_that_did_is_not()
    {
        var told = new ConcurrentQueue<UntypedPrompt>();
        _sessions.PromptNotTyped += told.Enqueue;
        var prompt = new string('я', 1001);

        await OpenAsync(Prompt, AgentKind.Claude, RunnerTyping.Typed);
        await OpenAsync(prompt, AgentKind.Codex, RunnerTyping.Unread);
        for (var i = 0; i < 100 && told.IsEmpty; i++) await Task.Delay(20);

        Assert.Equal(new UntypedPrompt(AgentKind.Codex, "main", "/p", PromptOutcome.NotTyped, prompt), Assert.Single(told));
    }

    [Fact]
    public async Task A_session_is_answered_at_once_and_its_prompt_is_asked_for_by_the_ticket()
    {
        var opened = await _sessions.OpenAsync(Request(), Prompt, false, Started);
        _sessions.RunnerAttached(await RunnerAsync(opened.Ticket, RunnerTyping.Typed));

        Assert.Equal(PromptOutcome.Waiting, opened.Prompt);
        Assert.Equal(PromptOutcome.Typed, await _sessions.PromptAsync(opened.Ticket!));
        Assert.Equal(PromptOutcome.Typed, await _sessions.PromptAsync(opened.Ticket!));
        await Assert.ThrowsAsync<BackendException>(() => _sessions.PromptAsync("0123456789abcdef0123456789abcdef"));
    }

    /// <summary>The session with what became of its prompt, as a client is answered.</summary>
    private async Task<OpenedSession> OpenOnAsync(LaunchRequest request, string prompt, SessionOpener open)
    {
        var opened = await _sessions.OpenAsync(request, prompt, false, open);
        return opened.Ticket is { } ticket
            ? opened with { Prompt = await _sessions.PromptAsync(ticket), Ticket = null }
            : opened;
    }

    private OpenedSessions Make(OpenedSessionTimes times)
    {
        var paths = AppPaths.For(Host.Current, _folder, _folder, _folder);
        return new OpenedSessions(AgentsService.Default(), new PromptFiles(paths), TimeProvider.System,
            NullLogger<OpenedSessions>.Instance, times);
    }

    private static LaunchRequest Request(AgentKind agent = AgentKind.Claude)
    {
        return new LaunchRequest("/p", "main", null, agent);
    }

    private static Task<LaunchOutcome> Started(LaunchRequest request)
    {
        return Task.FromResult<LaunchOutcome>(new LaunchOutcome.Started());
    }

    private Task<OpenedSession> OpenAsync(string prompt, AgentKind agent, params RunnerTyping[] answers)
    {
        return OpenOnAsync(Request(agent), prompt, async request =>
        {
            _sessions.RunnerAttached(await RunnerAsync(request.Ticket, answers));
            return new LaunchOutcome.Started();
        });
    }

    private Task<AttachedRunner> RunnerAsync(string? ticket, params RunnerTyping[] answers)
    {
        return RunnerAsync(ticket, [RunnerProtocol.CanType], answers);
    }

    /// <summary>A runner on a channel of its own, answering each attempt with the next answer, then with the last.</summary>
    private async Task<AttachedRunner> RunnerAsync(string? ticket, IReadOnlyList<string> can,
        params RunnerTyping[] answers)
    {
        var transport = LocalTransports.For(Path.Combine(_folder, Guid.NewGuid().ToString("N")[..8]), "r.sock");
        using var listener = transport.Listen();
        var accepting = listener.AcceptAsync(CancellationToken.None);
        var attempts = 0;
        var runner = new RpcConnection(transport.Connect()!, new RpcHandlers
        {
            Request = (_, parameters, _) =>
            {
                _typed.Enqueue((parameters.Get<string>("text"), parameters.Get<bool>("secondUnfolds")));
                _send.Enqueue(parameters.Get<bool>("send"));
                var answer = answers[Math.Min(attempts++, answers.Length - 1)];
                return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(new RunnerTypeResult(answer),
                    ProtocolJson.Info<RunnerTypeResult>()));
            }
        });
        var backend = new RpcConnection(await accepting, new RpcHandlers());
        _connections.AddRange([runner, backend]);
        runner.Start();
        backend.Start();
        return new AttachedRunner(new RunnerAttach(RunnerProtocol.Version, 1, 2, AgentKind.Claude, "main", "/p", can,
            DateTimeOffset.UnixEpoch, Ticket: ticket), backend);
    }
}
