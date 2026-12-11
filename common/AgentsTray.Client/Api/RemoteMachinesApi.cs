using AgentsTray.Domain.Config.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Client.Api;

internal sealed class RemoteMachinesApi(RemoteBackend backend) : IMachinesApi
{
    public Task<IReadOnlyList<Machine>> ListAsync(CancellationToken cancel = default)
    {
        return backend.CallAsync<IReadOnlyList<Machine>>(BackendProtocol.MachinesList, null, cancel);
    }
}
