using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

/// <summary><c>launch.automaticTerminal</c>: <see cref="ILaunchApi" />'s AutomaticTerminalAsync.</summary>
internal sealed class LaunchAutomaticTerminalEndpoint(ILaunchApi launch) : RpcEndpoint<string>
{
    public override string Method => BackendProtocol.LaunchAutomaticTerminal;

    protected override Task<string> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return launch.AutomaticTerminalAsync();
    }
}
