using AgentsTray.Backend.Rpc;
using AgentsTray.Client;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Tests;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Rpc;
using AgentsTray.Transport;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Backend.Tests.Rpc;

/// <summary>A server-mode backend on a real channel, the made-up data behind it (docs/protocol/relay.md).</summary>
public sealed class ServerModeTests : IAsyncLifetime
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "at-srv-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly ListLogger<BackendServer> _log = new();
    private LocalBackend _backend = null!;
    private RemoteBackend? _client;
    private BackendServer _server = null!;
    private Task _serving = Task.CompletedTask;

    public async Task InitializeAsync()
    {
        _backend = BackendFactory.Open(new BackendOptions(Host.Current, "agents-tray-cli", true)
            { Mode = BackendMode.Server }, NullLoggerFactory.Instance);
        _server = new BackendServer(_backend, LocalTransports.For(_folder, BackendProtocol.SocketName).Listen(), _log);
        _serving = _server.RunAsync();
        _client = await RemoteBackend.ConnectAsync(new BackendClientOptions(_folder, "tests"), NullLogger.Instance);
    }

    public async Task DisposeAsync()
    {
        if (_client is not null) await _client.DisposeAsync();
        await _server.DisposeAsync();
        await _serving;
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task The_desktop_parts_refuse_as_unsupported_and_each_refusal_is_logged()
    {
        var launch = await Assert.ThrowsAsync<BackendException>(() =>
            _client!.Launch.LaunchAsync(new LaunchRequest("/home/user", "main", null)));
        var apps = await Assert.ThrowsAsync<BackendException>(() => _client!.Launch.AppsAsync(true));
        var folder = await Assert.ThrowsAsync<BackendException>(() => _client!.Launch.OpenFolderAsync("/home/user"));

        Assert.All([launch, apps, folder], error => Assert.Equal(BackendErrorCode.Unsupported, error.Code));
        Assert.Contains("no desktop", launch.Message, StringComparison.Ordinal);
        Assert.Contains(_log.Lines, line => line.Level == LogLevel.Warning &&
                                            line.Text.Contains(BackendProtocol.LaunchApps, StringComparison.Ordinal) &&
                                            line.Text.Contains("Unsupported", StringComparison.Ordinal));
    }

    [Fact]
    public async Task What_needs_no_desktop_still_answers()
    {
        var snapshot = await _client!.Sessions.ScanAsync(new Domain.Sessions.SessionsQuery(false));
        var plans = await _client.Installations.InstallMethodsAsync(null, AgentKind.Claude);

        Assert.NotEmpty(snapshot.Sessions);
        Assert.NotEmpty(plans);
    }

    [Fact]
    public async Task A_runner_alone_keeps_a_server_backend_from_ending()
    {
        var runner = await AttachRunnerAsync();
        await _client!.DisposeAsync();
        _client = null;

        await Task.Delay(300);
        Assert.Null(_server.IdleSince);

        await runner.DisposeAsync();
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (_server.IdleSince is null && DateTime.UtcNow < deadline) await Task.Delay(20);
        Assert.NotNull(_server.IdleSince);
    }

    [Fact]
    public async Task The_askpass_question_gets_a_live_ticket_s_password_and_nothing_else()
    {
        using var ticket = _backend.Remote.Askpass.Issue("secret-password");
        await using var connection = Connect();

        var password = await connection.CallAsync<string>(BackendProtocol.AskpassPassword,
            RpcArgs.Of("reference", ticket.Reference, "prompt", "root@203.0.113.10's password: "));
        var unknown = await Assert.ThrowsAsync<BackendException>(() => connection.CallAsync<string>(
            BackendProtocol.AskpassPassword, RpcArgs.Of("reference", new string('0', 64), "prompt", "Password: ")));

        Assert.Equal("secret-password", password);
        Assert.Equal(BackendErrorCode.InvalidArgument, unknown.Code);
        Assert.DoesNotContain(_log.Lines, line => line.Text.Contains("secret-password", StringComparison.Ordinal) ||
                                                  line.Text.Contains(ticket.Reference, StringComparison.Ordinal));
    }

    private RpcConnection Connect()
    {
        var stream = LocalTransports.For(_folder, BackendProtocol.SocketName).Connect()
                     ?? throw new InvalidOperationException("The backend's channel is not there.");
        var connection = new RpcConnection(stream);
        connection.Start();
        return connection;
    }

    private async Task<RpcConnection> AttachRunnerAsync()
    {
        var connection = Connect();
        await connection.CallAsync<RunnerWelcome>(RunnerProtocol.Attach,
            new RunnerAttach(RunnerProtocol.Version, Environment.ProcessId, Environment.ProcessId, AgentKind.Claude,
                "main", _folder, [RunnerProtocol.CanStop], DateTimeOffset.UtcNow, "tests"));
        return connection;
    }
}
