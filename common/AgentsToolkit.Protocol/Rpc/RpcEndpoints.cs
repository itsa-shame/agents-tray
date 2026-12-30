using System.Text.Json;

namespace AgentsToolkit.Protocol.Rpc;

/// <summary>
///     A server's methods by name: the endpoint a request names answers it, any other name is an unknown method. Two
///     endpoints of one name are a mistake in the code and stop the server at its start.
/// </summary>
public sealed class RpcEndpoints
{
    /// <summary>The methods served, for the protocol's tests.</summary>
    public IReadOnlyCollection<string> Names => _endpoints.Keys;

    private readonly Dictionary<string, IRpcEndpoint> _endpoints = new(StringComparer.Ordinal);

    public RpcEndpoints(IEnumerable<IRpcEndpoint> endpoints)
    {
        foreach (var endpoint in endpoints)
        {
            if (_endpoints.TryAdd(endpoint.Method, endpoint)) continue;

            throw new InvalidOperationException(
                $"Two endpoints answer {endpoint.Method}: {_endpoints[endpoint.Method].GetType().Name} and " +
                $"{endpoint.GetType().Name}.");
        }
    }

    public Task<JsonElement?> HandleAsync(string method, RpcParams parameters, CancellationToken cancel)
    {
        return _endpoints.TryGetValue(method, out var endpoint)
            ? endpoint.HandleAsync(parameters, cancel)
            : throw RpcException.UnknownMethod(method);
    }
}
