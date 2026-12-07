using System.Collections.Concurrent;
using System.Text.Json;
using AgentsTray.Core.Instance.Protocol;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Json;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Rpc;
using AgentsTray.Transport;

namespace AgentsTray.Cli.Tests;

/// <summary>
///     A running backend as the CLI meets it: its channel in the data folder's backend folder, the hello, and
///     <c>launch.settings</c> answered with the settings (or the raw JSON given instead), every question kept; a silent
///     one never answers the question.
/// </summary>
internal sealed class FakeBackend : IAsyncDisposable
{
    public ConcurrentQueue<LaunchQuery> Queries { get; } = new();

    private readonly LaunchSettings? _answer;
    private readonly string? _rawAnswer;
    private readonly bool _silent;
    private readonly List<RpcConnection> _connections = [];
    private readonly string _home;
    private readonly ILocalListener _listener;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _accepting;

    public FakeBackend(string dataDir, string home, LaunchSettings? answer, string? rawAnswer = null, bool silent = false)
    {
        _answer = answer;
        _rawAnswer = rawAnswer;
        _silent = silent;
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

            var connection = new RpcConnection(stream, new RpcHandlers { Request = (method, p, _) => Handle(method, p) });
            _connections.Add(connection);
            connection.Start();
        }
    }

    private Task<JsonElement?> Handle(string method, RpcParams parameters)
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
            default:
                throw RpcException.UnknownMethod(method);
        }
    }
}
