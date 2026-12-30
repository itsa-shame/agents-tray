using System.Text.Json;
using AgentsToolkit.Protocol.Json;

namespace AgentsToolkit.Protocol.Rpc;

/// <summary>
///     A method with a result, written as its declared type <typeparamref name="TResult" /> (a hierarchy with its
///     kind), which the protocol's JSON context must know.
/// </summary>
public abstract class RpcEndpoint<TResult> : IRpcEndpoint
{
    public abstract string Method { get; }

    public async Task<JsonElement?> HandleAsync(RpcParams parameters, CancellationToken cancel)
    {
        var result = await ExecuteAsync(parameters, cancel).ConfigureAwait(false);
        return JsonSerializer.SerializeToElement(result, ProtocolJson.Info<TResult>());
    }

    /// <summary>What the call answers, with its parameters read by name.</summary>
    protected abstract Task<TResult> ExecuteAsync(RpcParams parameters, CancellationToken cancel);
}
