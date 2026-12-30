namespace AgentsToolkit.Protocol.Rpc;

/// <summary>JSON-RPC 2.0's error codes, and the protocol's own one: a <see cref="BackendException" />.</summary>
public static class RpcErrorCodes
{
    public const int ParseError = -32700;
    public const int InvalidRequest = -32600;
    public const int MethodNotFound = -32601;
    public const int InvalidParams = -32602;
    public const int InternalError = -32603;

    /// <summary>A call the backend refused or failed: <c>data.kind</c> is its <see cref="BackendErrorCode" />.</summary>
    public const int Backend = -32000;
}
