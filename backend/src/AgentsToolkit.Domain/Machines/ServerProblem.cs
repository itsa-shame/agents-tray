namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     Why a server's backend could not be reached through <c>ssh … relay</c>: the reason of a machine's connection state
///     (<see cref="MachineConnection" />).
/// </summary>
public enum ServerProblem
{
    /// <summary>This computer has no ssh.</summary>
    SshMissing,

    /// <summary>The server's host key is not trusted yet.</summary>
    HostKeyUnknown,

    /// <summary>The server presented another host key than the trusted one.</summary>
    HostKeyChanged,

    /// <summary>The server refused the key.</summary>
    AuthenticationFailed,

    /// <summary>The server could not be reached.</summary>
    Unreachable,

    /// <summary>The login worked; there is no server part (no <c>agents-toolkit-cli</c> where the tray installs it).</summary>
    NotInstalled,

    /// <summary>The server's backend speaks another protocol.</summary>
    OtherProtocol,

    /// <summary>The server's backend is of another build than this tray: the server part needs an update.</summary>
    OtherBuild,

    /// <summary>Anything else; the message says what.</summary>
    Failed
}
