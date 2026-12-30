using System.Text.Json;

namespace AgentsToolkit.Protocol.Rpc;

/// <summary>A method without a result: its answer is JSON null once the call is done.</summary>
public abstract class RpcEndpoint : IRpcEndpoint
{
    public abstract string Method { get; }

    public async Task<JsonElement?> HandleAsync(RpcParams parameters, CancellationToken cancel)
    {
        await ExecuteAsync(parameters, cancel).ConfigureAwait(false);
        return null;
    }

    /// <summary>What the call does, with its parameters read by name.</summary>
    protected abstract Task ExecuteAsync(RpcParams parameters, CancellationToken cancel);
}
