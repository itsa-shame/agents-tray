using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.MachineHost.Remote;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     The channel to a server's part (docs/remote-agents/PLAN.md, decision 6): each connection is a new
///     <c>ssh … agents-toolkit-cli relay</c>, whose stdin and stdout carry the machine protocol, then the hello. The
///     server's part must speak this machine protocol and be of this build (the server part is updated with the tray);
///     anything else fails as <see cref="BackendErrorCode.MachineUnavailable" /> with a
///     <see cref="ServerConnectException" /> inside.
/// </summary>
internal sealed class SshRelayConnector(IRemoteService remote, ServerMachine server, ILogger logger)
{
    /// <summary>The ssh login, a server part started there (its database made on the first start) and the hello.</summary>
    public static readonly TimeSpan HelloTimeout = TimeSpan.FromSeconds(30);

    /// <param name="forward">A loopback port of the server forwarded to this computer while the relay lives.</param>
    public async Task<RemoteMachineHost> ConnectAsync(RelayForward? forward = null, CancellationToken cancel = default)
    {
        SshProcess ssh;
        try
        {
            ssh = remote.StartRelay(server, forward);
        }
        catch (SshException error)
        {
            throw Fail(error.Failure);
        }

        var machine = await HelloAsync(ssh, cancel).ConfigureAwait(false);
        if (Mismatch(machine.Protocol, machine.Build) is { } mismatch)
        {
            await machine.DisposeAsync().ConfigureAwait(false);
            logger.LogWarning("server {Id}: {Problem}", server.Id, mismatch.Message);
            throw mismatch.AsBackendException();
        }

        logger.LogInformation("server {Id}: connected through ssh pid {Pid} (machine protocol {Protocol}, build {Build})",
            server.Id, ssh.Id, machine.Protocol, machine.Build);
        return machine;
    }

    /// <summary>Why a server's part is not one to talk to (another protocol or build); null when it is.</summary>
    internal static ServerConnectException? Mismatch(int protocol, string build)
    {
        if (protocol != MachineProtocol.Version)
            return new ServerConnectException(ServerProblem.OtherProtocol,
                $"The server part speaks machine protocol {protocol}, this tray {MachineProtocol.Version}: it needs an update.");

        return build != BackendBuild.Current
            ? new ServerConnectException(ServerProblem.OtherBuild,
                $"The server part is build {build}, this tray {BackendBuild.Current}: it needs an update.", build)
            : null;
    }

    /// <summary>The server after its welcome; when the hello fails (the channel is closed then), why.</summary>
    private async Task<RemoteMachineHost> HelloAsync(SshProcess ssh, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(HelloTimeout);
        try
        {
            return await RemoteMachineHost.ConnectAsync(ssh.AsStream(), limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw Fail(ServerProblem.Unreachable,
                $"The server did not answer within {HelloTimeout.TotalSeconds:0} s.");
        }
        catch (BackendException error) when (error.Code != BackendErrorCode.Unavailable)
        {
            // Something answered the hello with an error: a server part from before the machine protocol (it spoke the
            // clients' protocol and knows no such method), or one that cannot answer it. A machine never refuses a hello.
            throw Fail(ServerProblem.OtherProtocol,
                $"The server part does not answer the machine protocol ({error.Message}): it needs an update.");
        }
        catch (BackendException)
        {
            // The channel ended before the welcome: ssh has exited (the channel's disposal waited for that), and says why.
            throw Fail(ssh.Failure(await ssh.Exited.ConfigureAwait(false)));
        }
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
