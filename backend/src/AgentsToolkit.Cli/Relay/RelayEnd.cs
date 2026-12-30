namespace AgentsToolkit.Cli.Relay;

/// <summary>Which side of a relay closed first.</summary>
internal enum RelayEnd
{
    /// <summary>The caller's input ended (the local side closed ssh's stdin, or ssh went).</summary>
    Input,

    /// <summary>The backend closed the channel (it exited, or asked to).</summary>
    Backend
}
