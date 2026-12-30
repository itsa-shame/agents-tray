namespace AgentsToolkit.WinUI.TestEngine.Services.Models;

/// <summary>
///     An order the engine cannot carry out, answered to the client as a JSON-RPC error with <see cref="Code" /> and
///     <see cref="Details" /> (for a locator that found nothing: the window's tree).
/// </summary>
public sealed class EngineException(int code, string message, object? data = null) : Exception(message)
{
    public int Code { get; } = code;

    public object? Details { get; } = data;

    public static EngineException BadParams(string message)
    {
        return new EngineException(RpcErrorCodes.InvalidParams, message);
    }
}
