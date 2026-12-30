using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Cli.Mcp;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Cli.Tests.Mcp;

/// <summary>The tools of an agent on a server, in front of a played server part on the real channel.</summary>
public sealed class ServerTrayTests : IAsyncLifetime
{
    private const string Ticket = "0123456789abcdef0123456789abcdef";

    private readonly ConcurrentQueue<string> _asked = new();
    private readonly List<RpcConnection> _connections = [];
    private readonly TempDir _data = new();
    private readonly ILocalListener _listener;
    private readonly CancellationTokenSource _stop = new();
    private int _protocol = MachineProtocol.Version;
    private Task _accepting = Task.CompletedTask;

    public ServerTrayTests()
    {
        _listener = LocalTransports.For(_data.Path, BackendProtocol.SocketName).Listen();
    }

    public Task InitializeAsync()
    {
        _accepting = AcceptAsync();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Dispose();
        await _accepting;
        foreach (var connection in _connections) await connection.DisposeAsync();
        _data.Dispose();
    }

    [Fact]
    public async Task A_session_opens_on_the_server_and_the_user_is_sent_to_the_card_for_its_terminal()
    {
        var text = await new OpenSessionTool(Tray(), true).CallAsync(Arguments("codex"), CancellationToken.None);

        Assert.StartsWith($"Opened Codex (subscription Main) in {_data.Path}. The prompt is in its input", text,
            StringComparison.Ordinal);
        Assert.Contains("No terminal shows it yet", text, StringComparison.Ordinal);
        Assert.Equal([MachineProtocol.Hello, MachineProtocol.LaunchesOpenSession, MachineProtocol.LaunchesPrompt], _asked);
    }

    [Fact]
    public async Task The_targets_are_the_server_s_own()
    {
        var text = await new ListTargetsTool(Tray()).CallAsync(new RpcParams(default(JsonElement)), CancellationToken.None);

        var claude = JsonNode.Parse(text)!["agents"]![0]!["subscriptions"]!.AsArray();
        Assert.Equal(["main"], claude.Select(subscription => (string?)subscription!["id"]));
        Assert.Null(claude[0]!["server"]);
    }

    [Fact]
    public async Task A_part_of_another_version_and_one_that_does_not_run_are_told()
    {
        _protocol++;
        var other = await Assert.ThrowsAsync<McpToolException>(() => Tray().OpenAsync(CancellationToken.None));
        var none = await Assert.ThrowsAsync<McpToolException>(() =>
            new ServerTray(_data.Combine("nowhere"), NullLogger.Instance).OpenAsync(CancellationToken.None));

        Assert.Contains("another version", other.Message, StringComparison.Ordinal);
        Assert.Contains("does not run on this server", none.Message, StringComparison.Ordinal);
    }

    private ServerTray Tray()
    {
        return new ServerTray(_data.Path, NullLogger.Instance);
    }

    private RpcParams Arguments(string agent)
    {
        return new RpcParams(JsonSerializer.SerializeToElement(new JsonObject
            { ["agent"] = agent, ["folder"] = _data.Path, ["prompt"] = "Fix it" }));
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
            try
            {
                var connection = new RpcConnection(await _listener.AcceptAsync(_stop.Token),
                    new RpcHandlers { Request = (method, _, _) => Task.FromResult<JsonElement?>(Answer(method)) });
                _connections.Add(connection);
                connection.Start();
            }
            catch (Exception error) when (error is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
    }

    private JsonElement Answer(string method)
    {
        _asked.Enqueue(method);
        return method switch
        {
            MachineProtocol.Hello => Json(new MachineWelcome(_protocol, "x",
                new MachineState(AccountsState.Initial(DateTimeOffset.UnixEpoch).Accounts, LaunchConfigs.None,
                    AgentVersionPrefs.None))),
            MachineProtocol.LaunchesOpenSession => Json(
                new OpenedSession(new LaunchOutcome.Started(Ticket), PromptOutcome.Waiting) { Ticket = Ticket }),
            MachineProtocol.LaunchesPrompt => Json(PromptOutcome.Typed),
            _ => throw RpcException.UnknownMethod(method)
        };
    }

    private static JsonElement Json<T>(T value)
    {
        return JsonSerializer.SerializeToElement(value, ProtocolJson.Info<T>());
    }
}
