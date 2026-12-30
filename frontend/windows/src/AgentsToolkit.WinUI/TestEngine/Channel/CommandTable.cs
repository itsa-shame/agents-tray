using AgentsToolkit.WinUI.TestEngine.Services.Models;

namespace AgentsToolkit.WinUI.TestEngine.Channel;

/// <summary>The engine's methods by name; a handler's result is the JSON-RPC result.</summary>
public sealed class CommandTable
{
    public IReadOnlyCollection<string> Methods => _handlers.Keys;

    private readonly Dictionary<string, Func<RpcParams, CancellationToken, Task<object?>>> _handlers =
        new(StringComparer.Ordinal);

    public CommandTable Add(string method, Func<RpcParams, CancellationToken, Task<object?>> handler)
    {
        if (!_handlers.TryAdd(method, handler))
            throw new InvalidOperationException($"The method '{method}' is registered twice.");

        return this;
    }

    public Task<object?> InvokeAsync(string method, RpcParams parameters, CancellationToken cancellationToken)
    {
        return _handlers.TryGetValue(method, out var handler)
            ? handler(parameters, cancellationToken)
            : throw new EngineException(RpcErrorCodes.MethodNotFound, $"No method '{method}'.");
    }
}
