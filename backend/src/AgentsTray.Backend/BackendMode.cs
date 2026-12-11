namespace AgentsTray.Backend;

/// <summary>Where a backend runs: on a desktop for its tray client, or on a server for another machine's backend.</summary>
public enum BackendMode
{
    /// <summary>The tray's own backend: terminals, launch apps, the key ring; it ends 3 s after its last client.</summary>
    Desktop,

    /// <summary>
    ///     A server's (docs/protocol/relay.md): no desktop parts (they refuse as unsupported), the token key in a file of
    ///     the data folder, refused calls logged; it stays while a client or a runner is attached.
    /// </summary>
    Server
}
