namespace AgentsToolkit.Protocol.Rpc;

/// <summary>A request the handler cannot serve as asked: an unknown method, or parameters it cannot read.</summary>
public sealed class RpcException(int code, string message) : Exception(message)
{
    public int Code { get; } = code;

    public static RpcException UnknownMethod(string method)
    {
        return new RpcException(RpcErrorCodes.MethodNotFound, $"No method {method}.");
    }

    public static RpcException BadParams(string message)
    {
        return new RpcException(RpcErrorCodes.InvalidParams, message);
    }
}
