using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary><c>launch.automaticTerminal</c>: <see cref="ILaunchApi" />'s AutomaticTerminalAsync.</summary>
internal sealed class LaunchAutomaticTerminalEndpoint(ILaunchApi launch) : RpcEndpoint<string>
{
    public override string Method => BackendProtocol.LaunchAutomaticTerminal;

    protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.AutomaticTerminalAsync();
    }
}
