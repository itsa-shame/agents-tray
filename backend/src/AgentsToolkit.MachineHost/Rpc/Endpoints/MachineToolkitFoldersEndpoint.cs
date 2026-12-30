using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.toolkit.folders</c>: <see cref="IMachineToolkit" />'s FoldersAsync.</summary>
internal sealed class MachineToolkitFoldersEndpoint(IMachineToolkit toolkit) : RpcEndpoint<IReadOnlyList<string>>
{
    public override string Method => MachineProtocol.ToolkitFolders;

    protected override Task<IReadOnlyList<string>> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return toolkit.FoldersAsync(cancel);
    }
}
