namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     Why a host-key read, a probe or a run failed, typed so that each client words it in its own texts; the failure's
///     detail is the raw (scrubbed) text the server or ssh gave, never a sentence for the user.
/// </summary>
public enum SetupFailureReason
{
    /// <summary>This computer has no OpenSSH client.</summary>
    SshMissing,

    /// <summary>The server's host key is not trusted yet: <c>machines.hostKey</c>, then <c>machines.trustHostKey</c>.</summary>
    HostKeyUnknown,

    /// <summary>The server presented another host key than the trusted one.</summary>
    HostKeyChanged,

    /// <summary>The server refused the login (password, key, or the account is not there).</summary>
    AuthenticationFailed,

    /// <summary>The account's password has expired: it must be changed in a terminal first.</summary>
    PasswordExpired,

    /// <summary>The server could not be reached.</summary>
    Unreachable,

    /// <summary>The login is not root and the server has no sudo (a root login is needed).</summary>
    SudoMissing,

    /// <summary>sudo asks for a password and none was given (a key login without the sudo password).</summary>
    SudoPasswordNeeded,

    /// <summary>sudo refused the password.</summary>
    WrongPassword,

    /// <summary>The login may not use sudo (not in the sudoers file).</summary>
    NotAllowed,

    /// <summary>sudo requires a terminal (<c>Defaults requiretty</c>): a root login is needed.</summary>
    RequireTty,

    /// <summary>Not Debian 12+ or Ubuntu 22.04+.</summary>
    UnsupportedOs,

    /// <summary>Neither x86_64 nor aarch64.</summary>
    UnsupportedArchitecture,

    /// <summary>glibc older than 2.34 (the server part would not start).</summary>
    OldGlibc,

    /// <summary>Too little free space under /home.</summary>
    LowSpace,

    /// <summary>An account named like the service user exists that the tray did not create.</summary>
    ServiceUserTaken,

    /// <summary>The server part belongs to another tray install: only a clean is possible.</summary>
    ForeignInstall,

    /// <summary>The server part is of a newer build than this tray: only a clean is possible.</summary>
    NewerInstall,

    /// <summary>The install record does not read: only a clean is possible.</summary>
    BrokenInstall,

    /// <summary>No server part of this tray on the server (an update or a clean found none).</summary>
    NotInstalled,

    /// <summary>This tray carries no server archive for the server's architecture.</summary>
    ArchiveMissing,

    /// <summary>The archive arrived damaged (its SHA-256 differs).</summary>
    ArchiveDamaged,

    /// <summary>A step's script ended with an error; the detail is its output's end.</summary>
    StepFailed,

    /// <summary>The server's backend answered with another build than this tray's.</summary>
    BuildMismatch,

    /// <summary>The service user's key login or relay did not answer as it should after the install.</summary>
    VerifyFailed,

    /// <summary>The root helper did not run without a password (its rule or file is gone): clean with a setup login.</summary>
    HelperRefused,

    /// <summary>The setup session is unknown or has expired (30 min): probe again with the password.</summary>
    SessionExpired,

    /// <summary>Another run already works on this session or machine.</summary>
    Busy,

    /// <summary>The run was cancelled (<c>machines.cancel</c>); jobs already started on the server go on to their end.</summary>
    Cancelled,

    /// <summary>Anything else; the detail says what.</summary>
    Failed
}
