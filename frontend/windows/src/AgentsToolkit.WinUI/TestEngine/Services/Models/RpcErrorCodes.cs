namespace AgentsToolkit.WinUI.TestEngine.Services.Models;

/// <summary>JSON-RPC 2.0's error codes and the engine's own (from -32000 down).</summary>
public static class RpcErrorCodes
{
    public const int ParseError = -32700;
    public const int InvalidRequest = -32600;
    public const int MethodNotFound = -32601;
    public const int InvalidParams = -32602;
    public const int InternalError = -32603;

    /// <summary>No control matches the locator.</summary>
    public const int NotFound = -32001;

    /// <summary>More than one control matches the locator.</summary>
    public const int Ambiguous = -32002;

    /// <summary>The control is disabled or hidden, or cannot take this action.</summary>
    public const int NotActionable = -32003;

    /// <summary>A wait ran out of time.</summary>
    public const int Timeout = -32004;

    /// <summary>The app is not in a state for this order (not started yet, no menu shown, no dialog open).</summary>
    public const int WrongState = -32005;
}
