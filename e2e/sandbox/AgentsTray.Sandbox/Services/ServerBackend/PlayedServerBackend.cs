using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Folders;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Json;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Rpc;
using AgentsTray.Sandbox.Helpers;
using AgentsTray.Sandbox.Services.ServerSide;
using AgentsTray.Sandbox.Services.Ssh;
using AgentsTray.Sandbox.Storage.Servers;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Sandbox.Services.ServerBackend;

/// <summary>
///     A server backend's answers played from the fake server (Windows, or a scenario that asks for it): the protocol over
///     the relay's stdin and stdout with Protocol's own connection and JSON, so the wire is the real one. It answers what
///     the local backend asks a server: hello (the build setup uploaded, or the scenario's), the scan (the tmux stand-in's
///     sessions, the scenario's usage, the agents installed), history and recent folders (none), a stop, a copy's folder
///     (<c>launch.prepareFolder</c>) and the copies' methods (<see cref="PlayedCopies" />); every other method is refused as
///     <c>unsupported</c>, which the specs see as such. Nothing is stored: the published state is the defaults.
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
            BackendProtocol.Hello => Welcome(session),
            BackendProtocol.Exit => null,
            BackendProtocol.SessionsScan => new PlayedSessions(server, scenario, state).Scan(parameters.Get<SessionsQuery>("query")),
            BackendProtocol.SessionsHistory => new PlayedSessions(server, scenario, state)
                .History(parameters.Optional<List<string>>("excludeIds") ?? [], parameters.Get<int>("max")),
            BackendProtocol.SessionsRecentFolders => Array.Empty<string>(),
            BackendProtocol.SessionsStop => new PlayedSessions(server, scenario, state).Stop(parameters.Get<SessionStop>("stop")),
            BackendProtocol.LaunchPrepareFolder => copies.Prepare(parameters.Get<string>("name"), new CopySetup(false, LineEndingChoice.Lf)),
            BackendProtocol.FoldersPrepareCopy => copies.Prepare(parameters.Get<string>("name"), parameters.Get<CopySetup>("setup")),
            BackendProtocol.FoldersCopyRefs => copies.Refs(parameters.Get<string>("name")),
            BackendProtocol.FoldersMoveCopyRefs => copies.Move(parameters.Get<string>("name"), parameters.Get<IReadOnlyList<RefMove>>("moves")),
            BackendProtocol.FoldersSetAsideInCopy => copies.SetAside(parameters.Get<string>("name"), parameters.Get<string>("path")),
            BackendProtocol.FoldersRemoveCopy => Removed(copies, parameters.Get<string>("name")),
            _ => throw new BackendException(BackendErrorCode.Unsupported, $"{method}: not played by the fake server's backend")
        };
        return Task.FromResult<JsonElement?>(result is null ? null : Serialize(result));
    }

    private static BackendWelcome Welcome(ServerSession session)
    {
        var home = ServerPaths.Home(session.Server);
        var build = session.HelloBuild() ?? "";
        return new BackendWelcome(BackendProtocol.Version, new BackendInfo(home + "/.local/share/AgentsTray", true),
            PublishedState.Of(AppConfig.Defaults(home), AccountsState.Initial(DateTimeOffset.UtcNow)), build);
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
