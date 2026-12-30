namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>Why an <c>ssh</c> the tray started did not get through, as far as its exit code and its messages tell.</summary>
public enum SshFailureKind
{
    /// <summary>No <c>ssh</c> was found on this computer, or it could not be started.</summary>
    SshMissing,

    /// <summary>The server's host key is not among the trusted ones: it has to be confirmed first.</summary>
    HostKeyUnknown,

    /// <summary>The server presented another host key than the trusted one (a reinstall, or someone in between).</summary>
    HostKeyChanged,

    /// <summary>The server refused the login: the key or the password was not accepted.</summary>
    AuthenticationFailed,

    /// <summary>The server could not be reached: a name that does not resolve, a refused or timed-out connection.</summary>
    Unreachable,

    /// <summary>The login worked, the command was not found there (exit 127): the server part is not installed.</summary>
    RemoteCommandMissing,

    /// <summary>Anything else; the detail says what ssh said.</summary>
    Failed
}
