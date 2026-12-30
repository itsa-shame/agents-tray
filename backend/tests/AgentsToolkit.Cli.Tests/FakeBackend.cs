using System.Collections.Concurrent;
using System.Text.Json;
using AgentsToolkit.Core.Instance.Protocol;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Transport;

namespace AgentsToolkit.Cli.Tests;

/// <summary>
///     A running backend as the CLI meets it: its channel in the data folder's backend folder, the hello, and
///     <c>launch.settings</c> answered with the settings (or the raw JSON given instead), every question kept; a silent
///     one never answers the question. A runner's attach is taken (or refused), and the runner can be asked back.
/// </summary>
internal sealed class FakeBackend : IAsyncDisposable
{
    public ConcurrentQueue<LaunchQuery> Queries { get; } = new();

    public ConcurrentQueue<RunnerAttach> Attached { get; } = new();

    /// <summary>Every runner.end: the exit code and whether a stop ended the run.</summary>
    public ConcurrentQueue<(int ExitCode, bool Stopped)> Ended { get; } = new();

    /// <summary>The passwords askpass.password answers, by reference; another reference is refused.</summary>
    public ConcurrentDictionary<string, string> Passwords { get; } = new();

    /// <summary>The prompts askpass.password was asked with.</summary>
    public ConcurrentQueue<string> Prompts { get; } = new();

    /// <summary>Every launch.openSession: its request and prompt.</summary>
    public ConcurrentQueue<(LaunchRequest Request, string Prompt)> Opened { get; } = new();

    /// <summary>What came with each launch.openSession and launch.runHeadless: the token and whether to send.</summary>
    public ConcurrentQueue<(string? Token, bool Send)> Rights { get; } = new();

    /// <summary>What every call on headless runs answers.</summary>
    public HeadlessRun HeadlessAnswer { get; set; } = new("0123456789abcdef0123456789abcdef", AgentKind.Codex, "codex",
        "/p", DateTimeOffset.UnixEpoch, HeadlessState.Running);

    /// <summary>The calls on headless runs: the method, then the prompt or the run.</summary>
    public ConcurrentQueue<string> HeadlessCalls { get; } = new();

    public OpenedSession OpenAnswer { get; set; } =
        new(new LaunchOutcome.Started("a"), PromptOutcome.Typed);

    private readonly LaunchSettings? _answer;
    private readonly string? _rawAnswer;
    private readonly bool _silent;
    private readonly bool _refuseRunners;
    private readonly ConcurrentQueue<RpcConnection> _connections = new();
    private readonly string _home;
    private readonly ILocalListener _listener;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _accepting;
    private TaskCompletionSource<RpcConnection> _runner = NewRunnerWait();

    public FakeBackend(string dataDir, string home, LaunchSettings? answer, string? rawAnswer = null, bool silent = false,
        bool refuseRunners = false)
    {
        _answer = answer;
        _rawAnswer = rawAnswer;
        _silent = silent;
        _refuseRunners = refuseRunners;
        _home = home;
        _listener = LocalTransports.For(Path.Combine(dataDir, BackendProtocol.InstanceFolder), BackendProtocol.SocketName)
            .Listen();
        _accepting = AcceptAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Dispose();
        foreach (var connection in _connections) await connection.DisposeAsync();
        await _accepting;
    }

    /// <summary>The connection of the next runner that attaches (or of the one attached since the last wait).</summary>
    public async Task<RpcConnection> WaitForRunnerAsync(TimeSpan timeout)
    {
        var connection = await _runner.Task.WaitAsync(timeout);
        _runner = NewRunnerWait();
        return connection;
    }

    private static TaskCompletionSource<RpcConnection> NewRunnerWait()
    {
        return new TaskCompletionSource<RpcConnection>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            Stream stream;
            try
            {
                stream = await _listener.AcceptAsync(_stop.Token);
            }
            catch (Exception error) when (error is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }

            RpcConnection? connection = null;
            connection = new RpcConnection(stream,
                new RpcHandlers { Request = (method, p, _) => Handle(connection!, method, p) });
            _connections.Enqueue(connection);
            connection.Start();
        }
    }

    private Task<JsonElement?> Handle(RpcConnection connection, string method, RpcParams parameters)
    {
        switch (method)
        {
            case BackendProtocol.Hello:
                var welcome = new BackendWelcome(BackendProtocol.Version, new BackendInfo(_home, true),
                    PublishedState.Of(AppConfig.Defaults(_home), AccountsState.Initial(DateTimeOffset.UnixEpoch)));
                return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(welcome, ProtocolJson.Info<BackendWelcome>()));
            case BackendProtocol.LaunchSettings:
                Queries.Enqueue(new LaunchQuery(parameters.Get<AgentKind>("agent"), parameters.Get<string>("account"),
                    parameters.Optional<string>("config")));
                if (_silent) return new TaskCompletionSource<JsonElement?>().Task;

                using (var answer = JsonDocument.Parse(_rawAnswer ?? LaunchWire.Encode(_answer)))
                {
                    return Task.FromResult<JsonElement?>(answer.RootElement.Clone());
                }
            case BackendProtocol.LaunchOpenSession:
                Opened.Enqueue((parameters.Get<LaunchRequest>("request"), parameters.Get<string>("prompt")));
                Rights.Enqueue((parameters.Optional<string>("token"), parameters.Optional<bool>("send")));
                return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(OpenAnswer,
                    ProtocolJson.Info<OpenedSession>()));
            case BackendProtocol.LaunchRunHeadless or BackendProtocol.LaunchHeadlessRun
                or BackendProtocol.LaunchStopHeadless:
                HeadlessCalls.Enqueue($"{method} {parameters.Optional<string>("prompt") ?? parameters.Get<string>("id")}");
                if (method == BackendProtocol.LaunchRunHeadless)
                    Rights.Enqueue((parameters.Optional<string>("token"), false));
                return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(HeadlessAnswer,
                    ProtocolJson.Info<HeadlessRun>()));
            case RunnerProtocol.Attach:
                Attached.Enqueue(parameters.As<RunnerAttach>());
                if (_refuseRunners)
                    throw new BackendException(BackendErrorCode.InvalidArgument, "The backend speaks runner protocol 7.");

                _runner.TrySetResult(connection);
                return Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(new RunnerWelcome(1, 4242),
                    ProtocolJson.Info<RunnerWelcome>()));
            case RunnerProtocol.End:
                Ended.Enqueue((parameters.Get<int>("exitCode"), parameters.Get<bool>("stopped")));
                return Task.FromResult<JsonElement?>(null);
            case BackendProtocol.AskpassPassword:
                Prompts.Enqueue(parameters.Get<string>("prompt"));
                return Passwords.TryGetValue(parameters.Get<string>("reference"), out var password)
                    ? Task.FromResult<JsonElement?>(JsonSerializer.SerializeToElement(password, ProtocolJson.Info<string>()))
                    : throw new BackendException(BackendErrorCode.InvalidArgument, "No password is held for this reference.");
            default:
                throw RpcException.UnknownMethod(method);
        }
    }
}
