namespace AgentsToolkit.Protocol.Models;

/// <summary>What a runner did for <see cref="RunnerProtocol.Focus" />.</summary>
/// <param name="Selected">Its terminal tab is the selected one of its window now.</param>
/// <param name="Window">
///     The top-level window that shows the session, for the client to bring to the front (Windows: its handle, which
///     only the process with the user's last input may activate); null when there is none to bring.
/// </param>
public sealed record RunnerFocusResult(bool Selected, long? Window);
