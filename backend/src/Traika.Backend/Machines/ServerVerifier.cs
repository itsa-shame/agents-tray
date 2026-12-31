using Traika.Core.Services.ServerSetup.Abstractions;
using Traika.Core.Services.ServerSetup.Failures;
using Traika.Domain.Machines;
using Traika.Protocol;
using ServerMachine = Traika.Domain.Config.Machines.Machine;

namespace Traika.Backend.Machines;

/// <summary>
///     A setup's and an update's last check through the connection every later one makes (<see cref="ServerConnector" />):
///     the service user's key, <c>relay</c>, <c>hello</c>, the protocol and the build.
/// </summary>
public sealed class ServerVerifier(IServerConnector connector) : IServerVerifier
{
    public async Task<string> VerifyAsync(ServerMachine server, CancellationToken cancel)
    {
        try
        {
            await using var link = await connector.ConnectAsync(server, cancel).ConfigureAwait(false);
            return BackendBuild.Current;
        }
        catch (BackendException error) when (ServerConnectException.Of(error) is { } problem)
        {
            throw SetupFailedException.Of(ReasonOf(problem), SetupStep.Verify, error.Message);
        }
    }

    public static SetupFailureReason ReasonOf(ServerProblem problem)
    {
        return problem switch
        {
            ServerProblem.SshMissing => SetupFailureReason.SshMissing,
            ServerProblem.HostKeyUnknown => SetupFailureReason.HostKeyUnknown,
            ServerProblem.HostKeyChanged => SetupFailureReason.HostKeyChanged,
            ServerProblem.AuthenticationFailed => SetupFailureReason.AuthenticationFailed,
            ServerProblem.Unreachable => SetupFailureReason.Unreachable,
            ServerProblem.OtherProtocol or ServerProblem.OtherBuild => SetupFailureReason.BuildMismatch,
            _ => SetupFailureReason.VerifyFailed
        };
    }
}
