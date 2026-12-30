using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Machines.Endpoints;

/// <summary>
///     <c>askpass.password</c>: ssh's askpass helper (the CLI) asks for a setup run's password by the reference it was
///     started with. Neither the password nor the reference is logged.
/// </summary>
internal sealed class AskpassPasswordEndpoint(IRemoteService remote) : RpcEndpoint<string>
{
    public override string Method => BackendProtocol.AskpassPassword;

    protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return Task.FromResult(remote.Askpass.Answer(parameters.Get<string>("reference")) ??
                               throw new BackendException(BackendErrorCode.InvalidArgument,
                                   "No password is held for this reference."));
    }
}
