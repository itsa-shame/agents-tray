using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Json;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.ServerSide;
using AgentsToolkit.Sandbox.Services.Ssh;
using AgentsToolkit.Sandbox.Storage.Servers;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.ServerBackend;

/// <summary>
///     A server part's answers played from the fake server (Windows, or a scenario that asks for it): the machine protocol
///     over the relay's stdin and stdout with Protocol's own connection and JSON, so the wire is the real one. It answers
///     what the local backend asks a server: hello (the build setup uploaded, or the scenario's), the scan (the tmux
///     stand-in's sessions, the scenario's usage, the agents installed), history (none), a stop and the copies' methods
///     (<see cref="PlayedCopies" />); every other method is refused as <c>unsupported</c>, which the specs see as such.
///     Nothing is stored: the published state is the defaults.
/// </summary>
public sealed class PlayedServerBackend : IServerBackend
{
    public async Task<int> RelayAsync(ServerSession session)
    {
        var connection = new RpcConnection(new DuplexStream(session.Input, session.Output),
            new RpcHandlers { Request = (method, parameters, _) => AnswerAsync(session, method, parameters) });
        connection.Start();
        try
        {
            await connection.Completion.WaitAsync(session.Cut);
            return 0;
        }
        catch (OperationCanceledException)
        {
            session.Error(SshMessages.NotResponding(session.Settings.HostName));
            return SshMessages.Failure;
        }
        finally
        {
            await connection.DisposeAsync();
        }
    }

    private static Task<JsonElement?> AnswerAsync(ServerSession session, string method, RpcParams parameters)
    {
        session.Server.Record(new JsonObject { ["program"] = "backend", ["kind"] = method });
        var server = session.Server;
        var state = session.State();
        // Read again for each call: a test changes the scenario (usage, build) while the connection runs.
        var scenario = server.Scenario();
        var copies = new PlayedCopies(server, scenario.Git ?? "git");
        object? result = method switch
        {
            MachineProtocol.Hello => Welcome(session),
            MachineProtocol.ScansScan => new PlayedSessions(server, scenario, state).Scan(parameters.Get<SessionsQuery>("query")),
            MachineProtocol.ScansHistory => new PlayedSessions(server, scenario, state)
                .History(parameters.Optional<List<string>>("excludeIds") ?? [], parameters.Get<int>("max")),
            MachineProtocol.SessionsStop => new PlayedSessions(server, scenario, state).Stop(parameters.Get<SessionStop>("stop")),
            MachineProtocol.CopiesPrepare => copies.Prepare(parameters.Get<string>("name"), parameters.Get<CopySetup>("setup")),
            MachineProtocol.CopiesRefs => copies.Refs(parameters.Get<string>("name")),
            MachineProtocol.CopiesMoveRefs => copies.Move(parameters.Get<string>("name"), parameters.Get<IReadOnlyList<RefMove>>("moves")),
            MachineProtocol.CopiesSetAside => copies.SetAside(parameters.Get<string>("name"), parameters.Get<string>("path")),
            MachineProtocol.CopiesRemove => Removed(copies, parameters.Get<string>("name")),
            _ => throw new BackendException(BackendErrorCode.Unsupported, $"{method}: not played by the fake server's part")
        };
        return Task.FromResult<JsonElement?>(result is null ? null : Serialize(result));
    }

    private static MachineWelcome Welcome(ServerSession session)
    {
        var defaults = AppConfig.Defaults(ServerPaths.Home(session.Server));
        return new MachineWelcome(MachineProtocol.Version, session.HelloBuild() ?? "",
            new MachineState(AccountsState.Initial(DateTimeOffset.UtcNow).Accounts, defaults.LaunchConfigs,
                defaults.Versions));
    }

    private static object? Removed(PlayedCopies copies, string name)
    {
        copies.Remove(name);
        return null;
    }

    private static JsonElement Serialize(object value)
    {
        // A stop outcome goes as its base type: the wire names its kind (DomainPolymorphism).
        var type = value is SessionStopOutcome ? typeof(SessionStopOutcome) : value.GetType();
        return JsonSerializer.SerializeToElement(value, type, ProtocolJson.Options);
    }
}
