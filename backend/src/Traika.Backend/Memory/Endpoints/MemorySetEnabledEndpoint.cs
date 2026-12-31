using Traika.Domain.Memory;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Memory.Endpoints;

/// <summary><c>memory.setEnabled</c>: <see cref="IMemoryApi" />'s SetEnabledAsync.</summary>
internal sealed class MemorySetEnabledEndpoint(IMemoryApi memory) : RpcEndpoint<MemoryInfo>
{
    public override string Method => BackendProtocol.MemorySetEnabled;

    protected override Task<MemoryInfo> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return memory.SetEnabledAsync(parameters.Get<bool>("enabled"), cancel);
    }
}
