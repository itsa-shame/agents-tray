using System.Text.Json;

namespace AgentsToolkit.Protocol.Rpc;

/// <summary>
///     One method a JSON-RPC server answers: its name on the wire and what a call of it does. A server's methods are
///     classes of this interface, one a method, each beside the feature it belongs to; the server finds them itself
///     (its services are scanned for them) and <see cref="RpcEndpoints" /> picks the one a request names. Adding a method
///     is adding its class: nothing else lists it.
/// </summary>
public interface IRpcEndpoint
{
    /// <summary>The method's name on the wire (<c>subscriptions.rename</c>).</summary>
    string Method { get; }

    /// <summary>
    ///     Answers a call: the result as JSON (null = JSON null). Runs on the connection's reading thread up to its first
    ///     wait, so what it changes before that is changed in the order the requests came. Throws
    ///     <see cref="RpcException" /> for bad parameters and <see cref="BackendException" /> for a call that failed.
    /// </summary>
    Task<JsonElement?> HandleAsync(RpcParams parameters, CancellationToken cancel);
}
