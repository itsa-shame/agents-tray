namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     What the setup login found on a server (docs/remote-agents/PLAN.md, Setting a machine up, step 3), and the setup
///     session it opened: <c>machines.setUp</c> and <c>machines.clean</c> name the session, so the password is sent once.
///     A login that did not get through (or no root access) has a <see cref="Failure" /> and no session; a server the
///     tray cannot set up (an old OS, a foreign install) has both: the failure, and a session for a clean.
/// </summary>
public sealed record MachineProbe
{
    /// <summary>The setup session (random, 30 minutes at most); null when the login or root access failed.</summary>
    public string? Session { get; init; }

    /// <summary>Why the server cannot be set up as it is; null when it can.</summary>
    public SetupFailure? Failure { get; init; }

    /// <summary><c>ID</c> of /etc/os-release: <c>debian</c>, <c>ubuntu</c>.</summary>
    public string? OsId { get; init; }

    /// <summary><c>VERSION_ID</c> of /etc/os-release: <c>12</c>, <c>24.04</c>.</summary>
    public string? OsVersion { get; init; }

    /// <summary><c>PRETTY_NAME</c> of /etc/os-release.</summary>
    public string? OsName { get; init; }

    /// <summary>The processor as <c>uname -m</c> names it: <c>x86_64</c>, <c>aarch64</c>.</summary>
    public string? Cpu { get; init; }

    /// <summary>The server part's build for it; null for an architecture it is not built for.</summary>
    public ServerArchitecture? Architecture { get; init; }

    /// <summary>How the login reaches root; null when it does not.</summary>
    public RootAccess? RootAccess { get; init; }

    /// <summary>Free space under /home, in MiB.</summary>
    public long FreeMegabytes { get; init; }

    /// <summary>The C library's version: <c>2.36</c>.</summary>
    public string? Glibc { get; init; }

    /// <summary>Whether systemd runs (linger is possible).</summary>
    public bool Systemd { get; init; }

    /// <summary>The packages setup would add (sudo among them when it is missing).</summary>
    public IReadOnlyList<string> MissingPackages { get; init; } = [];

    /// <summary>A server part already there, by its install record; null when there is none.</summary>
    public ExistingInstall? Existing { get; init; }
}
