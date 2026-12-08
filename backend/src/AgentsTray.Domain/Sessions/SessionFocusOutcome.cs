namespace AgentsTray.Domain.Sessions;

/// <summary>The backend's part of bringing a session forward.</summary>
/// <param name="Handled">
///     The session's runner (the CLI that started it from the tray) selected its terminal tab; false when it has none, or
///     it could not: the client then looks for the session's window itself.
/// </param>
/// <param name="Window">
///     The window the client brings to the front (Windows: its handle); null when nothing is left to bring.
/// </param>
public sealed record SessionFocusOutcome(bool Handled, long? Window)
{
    public static SessionFocusOutcome NotHandled { get; } = new(false, null);
}
