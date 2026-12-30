using System.Text.Json;

namespace AgentsToolkit.Protocol.Rpc;

/// <summary>What an <see cref="RpcConnection" /> does with what arrives.</summary>
public sealed record RpcHandlers
{
    /// <summary>
    ///     A request: called on the reading thread, in the order requests arrive; its result is the answer (null = JSON
    ///     null). Throw <see cref="RpcException" /> for an unknown method or bad parameters, <see cref="BackendException" />
    ///     for a call that failed. Null: every request is an unknown method.
    /// </summary>
    public Func<string, RpcParams, CancellationToken, Task<JsonElement?>>? Request { get; init; }

    /// <summary>A notification: called on the reading thread, before any later message is read.</summary>
    public Action<string, RpcParams>? Notification { get; init; }

    /// <summary>A handler's failure that is neither of the above (a bug): for the log; the peer gets an internal error.</summary>
    public Action<string, Exception>? Error { get; init; }

    /// <summary>
    ///     A request answered with a <see cref="BackendException" /> (refused, or failed in a way the peer is told): for
    ///     the log. Its message never holds a secret.
    /// </summary>
    public Action<string, BackendException>? Refused { get; init; }
}
