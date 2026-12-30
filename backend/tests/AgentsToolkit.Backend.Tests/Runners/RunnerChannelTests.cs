using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Client;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Runners;

/// <summary>
///     A runner and a client on the backend's real channel, the made-up backend behind it. The session is a sleeping
///     child process of the tests, so a stop that falls back to the process tree ends nothing else.
/// </summary>
public sealed class RunnerChannelTests : IAsyncLifetime
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "at-runner-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly ConcurrentQueue<(string Method, int Pid, int? Spare)> _asked = new();
    private readonly List<RpcConnection> _runners = [];
    private RemoteBackend? _client;
    private BackendServer _server = null!;
    private Task _serving = Task.CompletedTask;
    private Process _session = null!;

    public async Task InitializeAsync()
    {
        var backend = BackendFactory.Open(new BackendOptions(Host.Current, "agents-toolkit-cli", true),
            NullLoggerFactory.Instance);
        var listener = LocalTransports.For(_folder, BackendProtocol.SocketName).Listen();
        _server = new BackendServer(backend, listener, NullLogger<BackendServer>.Instance);
        _serving = _server.RunAsync();
        _client = await RemoteBackend.ConnectAsync(new BackendClientOptions(_folder, "tests"), NullLogger.Instance);
        _session = Sleeper();
    }

    public async Task DisposeAsync()
    {
        foreach (var runner in _runners) await runner.DisposeAsync();
        if (_client is not null) await _client.DisposeAsync();
        await _server.DisposeAsync();
        await _serving;
        if (!_session.HasExited) _session.Kill();
        _session.Dispose();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task The_runner_selects_its_tab_and_names_the_window_for_the_client()
    {
        await AttachAsync(_session.Id);

        var outcome = await _client!.Sessions.FocusAsync(null, _session.Id);

        Assert.Equal(new SessionFocusOutcome(true, 0x2a04c8), outcome);
        Assert.Equal((RunnerProtocol.Focus, _session.Id, (int?)null), Assert.Single(_asked));
    }

    [Fact]
    public async Task The_runner_stops_its_session_and_the_backend_is_spared()
    {
        await AttachAsync(_session.Id);

        var outcome = await _client!.Sessions.StopAsync(Stop());

        Assert.Equal(new SessionStopOutcome.Stopped(2, 3), outcome);
        Assert.Equal((RunnerProtocol.Stop, _session.Id, (int?)Environment.ProcessId), Assert.Single(_asked));
        Assert.False(_session.HasExited);
    }

    [Fact]
    public async Task A_runner_that_refuses_leaves_the_stop_to_the_process_tree()
    {
        await AttachAsync(_session.Id, refuse: true);

        var outcome = await _client!.Sessions.StopAsync(Stop());

        Assert.IsType<SessionStopOutcome.Stopped>(outcome);
        Assert.True(_session.WaitForExit(10_000));
    }

    [Fact]
    public async Task A_session_whose_runner_went_is_not_handled()
    {
        var runner = await AttachAsync(_session.Id);
        await runner.DisposeAsync();

        SessionFocusOutcome outcome;
        var deadline = DateTime.UtcNow.AddSeconds(5);
        do
        {
            outcome = await _client!.Sessions.FocusAsync(null, _session.Id);
        } while (outcome.Handled && DateTime.UtcNow < deadline);

        Assert.Equal(SessionFocusOutcome.NotHandled, outcome);
    }

    [Fact]
    public async Task A_session_without_a_runner_is_not_handled()
    {
        Assert.Equal(SessionFocusOutcome.NotHandled, await _client!.Sessions.FocusAsync(null, _session.Id));
    }

    [Fact]
    public async Task A_runner_of_another_protocol_is_refused()
    {
        var error = await Assert.ThrowsAsync<BackendException>(() => AttachAsync(_session.Id, protocol: 99));

        Assert.Equal(BackendErrorCode.InvalidArgument, error.Code);
        Assert.Contains("runner protocol", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_runner_keeps_no_backend_running_and_hears_no_notification()
    {
        var notified = 0;
        await AttachAsync(_session.Id, onNotification: () => Interlocked.Increment(ref notified));
        await _client!.Settings.SetLanguageAsync(Language.Ru);
        await _client.DisposeAsync();
        _client = null;

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (_server.IdleSince is null && DateTime.UtcNow < deadline) await Task.Delay(20);

        Assert.NotNull(_server.IdleSince);
        Assert.Equal(0, notified);
    }

    private SessionStop Stop()
    {
        return new SessionStop(_session.Id, null, DateTimeOffset.UnixEpoch, "11111111-2222-4333-8444-555555555551");
    }

    /// <summary>A runner on its own connection: attached, answering as asked, every request kept.</summary>
    private async Task<RpcConnection> AttachAsync(int agentPid, bool refuse = false, int protocol = RunnerProtocol.Version,
        Action? onNotification = null)
    {
        var stream = LocalTransports.For(_folder, BackendProtocol.SocketName).Connect()
                     ?? throw new InvalidOperationException("The backend's channel is not there.");
        var connection = new RpcConnection(stream, new RpcHandlers
        {
            Request = (method, parameters, _) => Answer(method, parameters, refuse),
            Notification = (_, _) => onNotification?.Invoke()
        });
        _runners.Add(connection);
        connection.Start();
        var attach = new RunnerAttach(protocol, agentPid, agentPid, AgentKind.Claude, "main", _folder,
            [RunnerProtocol.CanFocus, RunnerProtocol.CanStop], DateTimeOffset.UtcNow, "tests");
        var welcome = await connection.CallAsync<RunnerWelcome>(RunnerProtocol.Attach, attach);
        Assert.Equal(RunnerProtocol.Version, welcome.Protocol);
        Assert.Equal(Environment.ProcessId, welcome.BackendPid);
        return connection;
    }

    private Task<JsonElement?> Answer(string method, RpcParams parameters, bool refuse)
    {
        _asked.Enqueue((method, parameters.Get<int>("pid"),
            method == RunnerProtocol.Stop ? parameters.Get<int>("spare") : null));
        if (refuse) throw new BackendException(BackendErrorCode.InvalidArgument, "not mine");

        return Task.FromResult<JsonElement?>(method switch
        {
            RunnerProtocol.Focus => JsonSerializer.SerializeToElement(new RunnerFocusResult(true, 0x2a04c8),
                ProtocolJson.Info<RunnerFocusResult>()),
            RunnerProtocol.Stop => JsonSerializer.SerializeToElement(new RunnerStopResult(2, 3),
                ProtocolJson.Info<RunnerStopResult>()),
            _ => throw RpcException.UnknownMethod(method)
        });
    }

    private static Process Sleeper()
    {
        var start = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("ping", ["-n", "60", "127.0.0.1"])
            : new ProcessStartInfo("sleep", ["60"]);
        start.CreateNoWindow = true;
        start.UseShellExecute = false;
        start.RedirectStandardOutput = true;
        return Process.Start(start) ?? throw new InvalidOperationException("The sleeper did not start.");
    }
}
