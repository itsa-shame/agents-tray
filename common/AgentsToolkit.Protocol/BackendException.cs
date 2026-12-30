namespace AgentsToolkit.Protocol;

/// <summary>A backend call that failed: the reason as a code, the backend's message for the user, never a secret.</summary>
public sealed class BackendException(BackendErrorCode code, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public BackendErrorCode Code { get; } = code;
}
