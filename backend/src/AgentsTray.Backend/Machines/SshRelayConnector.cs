using AgentsTray.Client;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.Remote.Ssh;
using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Rpc;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     The channel to a server's backend (docs/remote-agents/PLAN.md, decision 6): each connection is a new
///     <c>ssh … agents-tray-cli relay</c>, whose stdin and stdout carry the protocol, then the hello. The server's
///     backend must speak this protocol and be of this build (the server part is updated with the tray); anything else
///     fails as <see cref="BackendErrorCode.MachineUnavailable" /> with a <see cref="ServerConnectException" /> inside.
/// </summary>
public sealed class SshRelayConnector(IRemoteService remote, ServerMachine server, ILogger logger) : IBackendConnector
{
    /// <summary>What the server's backend logs as its client.</summary>
    public const string ClientName = "agents-tray-backend over ssh";

    /// <summary>The ssh login, a backend started on the server (its database made on the first start) and the hello.</summary>
    public static readonly TimeSpan HelloTimeout = TimeSpan.FromSeconds(30);

    public async Task<(RpcConnection Connection, BackendWelcome Welcome)> ConnectAsync(RpcHandlers handlers,
        CancellationToken cancel = default)
    {
        SshProcess ssh;
        try
        {
            ssh = remote.StartRelay(server);
        }
        catch (SshException error)
        {
            throw Fail(error.Failure);
        }

        var connection = new RpcConnection(ssh.AsStream(), handlers);
        connection.Start();
        var welcome = await HelloAsync(connection, ssh, cancel).ConfigureAwait(false);
        if (Mismatch(welcome) is { } mismatch)
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            logger.LogWarning("server {Id}: {Problem}", server.Id, mismatch.Message);
            throw mismatch.AsBackendException();
        }

        logger.LogInformation("server {Id}: connected through ssh pid {Pid} (protocol {Protocol}, build {Build})",
            server.Id, ssh.Id, welcome.Protocol, welcome.Build ?? "?");
        return (connection, welcome);
    }

    /// <summary>The welcome; when the hello fails (the connection is disposed then), why ssh ended.</summary>
    private async Task<BackendWelcome> HelloAsync(RpcConnection connection, SshProcess ssh, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(HelloTimeout);
        try
        {
            return await BackendHandshake.HelloAsync(connection, ClientName, limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw Fail(ServerProblem.Unreachable,
                $"The server did not answer within {HelloTimeout.TotalSeconds:0} s.");
        }
        catch (BackendException)
        {
            // The connection ended before the welcome: ssh has exited (its disposal waited for that), and says why.
            throw Fail(ssh.Failure(await ssh.Exited.ConfigureAwait(false)));
        }
    }

    /// <summary>Why a server's backend is not one to talk to (another protocol or build); null when it is.</summary>
    internal static ServerConnectException? Mismatch(BackendWelcome welcome)
    {
        if (welcome.Protocol != BackendProtocol.Version)
            return new ServerConnectException(ServerProblem.OtherProtocol,
                $"The server's backend speaks protocol {welcome.Protocol}, this tray {BackendProtocol.Version}.");

        return welcome.Build != BackendBuild.Current
            ? new ServerConnectException(ServerProblem.OtherBuild,
                $"The server part is build {welcome.Build ?? "?"}, this tray {BackendBuild.Current}: it needs an update.",
                welcome.Build)
            : null;
    }

    private BackendException Fail(SshFailure failure)
    {
        var problem = failure.Kind switch
        {
            SshFailureKind.SshMissing => ServerProblem.SshMissing,
            SshFailureKind.HostKeyUnknown => ServerProblem.HostKeyUnknown,
            SshFailureKind.HostKeyChanged => ServerProblem.HostKeyChanged,
            SshFailureKind.AuthenticationFailed => ServerProblem.AuthenticationFailed,
            SshFailureKind.Unreachable => ServerProblem.Unreachable,
            SshFailureKind.RemoteCommandMissing => ServerProblem.NotInstalled,
            _ => ServerProblem.Failed
        };
        return Fail(problem, failure.Detail);
    }

    private BackendException Fail(ServerProblem problem, string message)
    {
        logger.LogWarning("server {Id}: {Problem}: {Message}", server.Id, problem, message);
        return new ServerConnectException(problem, message).AsBackendException();
    }
}
