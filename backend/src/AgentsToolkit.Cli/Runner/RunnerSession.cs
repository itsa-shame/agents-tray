using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Runner;

/// <summary>
///     The runner's connection to the backend while its agent runs (<see cref="RunnerProtocol" />): attaches when the
///     backend's channel is there, serves the backend's requests through <see cref="IRunnerPlatform" />, and when the
///     backend goes (an update, the tray quit) waits for the next one. Never starts a backend nor asks one to exit; a
///     failure here never touches the agent.
/// </summary>
internal sealed class RunnerSession : IAsyncDisposable
{
    /// <summary>Whether a backend has the runner attached now.</summary>
    public bool IsAttached => Volatile.Read(ref _attached) is not null;

    /// <summary>How long a backend has to answer the attach.</summary>
    private static readonly TimeSpan AttachTimeout = TimeSpan.FromSeconds(5);

    /// <summary>How long the end of the run waits for the requests still being served (a stop ends the agent first).</summary>
    private static readonly TimeSpan InFlightWait = TimeSpan.FromSeconds(5);

    private readonly RunnerAttach _attach;
    private readonly CancellationTokenSource _closing = new();
    private readonly ConcurrentDictionary<Task, byte> _inFlight = new();
    private readonly ILogger _logger;
    private readonly IRunnerPlatform _platform;
    private readonly ILocalTransport _transport;
    private RpcConnection? _attached;
    private string? _lastProblem;
    private Task _loop = Task.CompletedTask;

    /// <param name="backendDir">The backend's instance folder (its lock and channel).</param>
    public RunnerSession(string backendDir, RunnerAttach attach, IRunnerPlatform platform, ILogger logger)
    {
        _transport = LocalTransports.For(backendDir, BackendProtocol.SocketName);
        _attach = attach;
        _platform = platform;
        _logger = logger;
    }

    public async ValueTask DisposeAsync()
    {
        await _closing.CancelAsync().ConfigureAwait(false);
        await _loop.ConfigureAwait(false);
        _closing.Dispose();
    }

    public void Start()
    {
        _loop = Task.Run(LoopAsync);
    }

    /// <summary>
    ///     Tells an attached backend how the run ends (<see cref="RunnerProtocol.End" />), waiting at most
    ///     <see cref="RunnerProtocol.EndTimeout" />; without a backend, or when it does not answer, the run ends anyway.
    ///     A request still being served goes first: a stop ends the agent, and so the run, before its answer is sent.
    /// </summary>
    public async Task EndAsync(int exitCode, bool stopped)
    {
        if (!_inFlight.IsEmpty)
        {
            try
            {
                await Task.WhenAll(_inFlight.Keys).WaitAsync(InFlightWait).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                _logger.LogWarning("runner: a request of the backend was still being served when the run ended");
            }
        }

        if (Volatile.Read(ref _attached) is not { } connection) return;

        try
        {
            await connection.CallAsync(RunnerProtocol.End, RpcArgs.Of("exitCode", exitCode, "stopped", stopped))
                .WaitAsync(RunnerProtocol.EndTimeout).ConfigureAwait(false);
        }
        catch (Exception error) when (error is BackendException or TimeoutException)
        {
            _logger.LogWarning("runner: the backend did not take the end of the run: {Message}", error.Message);
        }
    }

    private async Task LoopAsync()
    {
        var cancel = _closing.Token;
        while (!cancel.IsCancellationRequested)
        {
            TimeSpan wait;
            try
            {
                wait = _transport.Connect() is { } stream ? await ServeAsync(stream, cancel).ConfigureAwait(false)
                    : RunnerProtocol.RetryEvery;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Problem($"the backend's channel failed: {error.Message}");
                wait = RunnerProtocol.RetryEvery;
            }

            try
            {
                await Task.Delay(wait, cancel).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>One connection: the attach, then the backend's requests until it closes. How long to wait for the next.</summary>
    private async Task<TimeSpan> ServeAsync(Stream stream, CancellationToken cancel)
    {
        await using var connection = new RpcConnection(stream, new RpcHandlers
        {
            Request = HandleAsync,
            Error = (method, error) => _logger.LogError(error, "runner: {Method} failed", method)
        });
        connection.Start();
        RunnerWelcome welcome;
        try
        {
            welcome = await connection.CallAsync<RunnerWelcome>(RunnerProtocol.Attach, _attach, cancel)
                .WaitAsync(AttachTimeout, cancel).ConfigureAwait(false);
        }
        catch (BackendException error) when (error.Code != BackendErrorCode.Unavailable)
        {
            // Another version, or a backend from before runners (an unknown method): it will not change soon.
            Problem($"the backend refused the attach: {error.Message}");
            return RunnerProtocol.RetryRefusedEvery;
        }
        catch (Exception error) when (error is BackendException or TimeoutException)
        {
            return RunnerProtocol.RetryEvery;
        }

        _lastProblem = null;
        _logger.LogInformation("runner: attached to the backend (pid {Backend}); agent pid {Agent}, can {Can}",
            welcome.BackendPid, _attach.AgentPid, _attach.Can.Count == 0 ? "nothing more" : string.Join(",", _attach.Can));
        Volatile.Write(ref _attached, connection);
        try
        {
            await connection.Completion.WaitAsync(cancel).ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _attached, null);
        }

        _logger.LogInformation("runner: the backend (pid {Backend}) went away", welcome.BackendPid);
        return RunnerProtocol.RetryEvery;
    }

    private Task<JsonElement?> HandleAsync(string method, RpcParams parameters, CancellationToken cancel)
    {
        switch (method)
        {
            case RunnerProtocol.Focus:
                var focusPid = parameters.Get<int>("pid");
                return Run(method, () => _platform.Focus(focusPid));
            case RunnerProtocol.Stop:
                var stopPid = parameters.Get<int>("pid");
                var spare = parameters.Get<int>("spare");
                var closeWindow = parameters.Optional<bool>("closeWindow");
                return Run(method, () => _platform.Stop(stopPid, spare, closeWindow));
            case RunnerProtocol.Type:
                var text = parameters.Get<string>("text");
                var secondUnfolds = parameters.Optional<bool>("secondUnfolds");
                var send = parameters.Optional<bool>("send");
                return Run(method, () => _platform.Type(text, secondUnfolds, send));
            default:
                throw RpcException.UnknownMethod(method);
        }
    }

    /// <summary>
    ///     A request on a thread of its own (UI Automation wants a COM apartment and may wait on the terminal), off the
    ///     connection's reading thread; its result as the answer. The answer's task completes on that thread, so the
    ///     connection queues the answer there, before the request counts as served (<see cref="EndAsync" />).
    /// </summary>
    private Task<JsonElement?> Run<T>(string method, Func<T> work)
    {
        var answer = new TaskCompletionSource<JsonElement?>();
        var served = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _inFlight[served.Task] = 0;
        var thread = new Thread(() =>
        {
            var watch = Stopwatch.StartNew();
            try
            {
                var result = work();
                _logger.LogInformation("runner: {Method} -> {Result} in {Ms} ms", method, result,
                    watch.ElapsedMilliseconds);
                answer.SetResult(JsonSerializer.SerializeToElement(result, ProtocolJson.Info<T>()));
            }
            catch (Exception error)
            {
                if (error is not BackendException) _logger.LogError(error, "runner: {Method} failed", method);
                answer.SetException(error);
            }
            finally
            {
                _inFlight.TryRemove(served.Task, out _);
                served.SetResult();
            }
        }) { IsBackground = true, Name = "runner " + method };
        thread.Start();
        return answer.Task;
    }

    /// <summary>A failure to reach the backend, logged once until it changes or an attach succeeds.</summary>
    private void Problem(string problem)
    {
        if (problem == _lastProblem) return;

        _lastProblem = problem;
        _logger.LogWarning("runner: {Problem}", problem);
    }
}
