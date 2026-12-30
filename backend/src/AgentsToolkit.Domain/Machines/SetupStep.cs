namespace AgentsToolkit.Domain.Machines;

/// <summary>The steps of a setup, an update and a clean, as <c>machines.progress</c> names them.</summary>
public enum SetupStep
{
    /// <summary>What the server is (the setup login's probe; an update's look at the server part).</summary>
    Probe,

    /// <summary>The install record of this tray install, before anything else changes.</summary>
    Prepare,

    /// <summary>The packages the server part needs (a detached job on the server).</summary>
    Packages,

    /// <summary>The service user and the key the tray logs in with afterwards.</summary>
    ServiceUser,

    /// <summary>Linger for the service user (unavailable where systemd does not run).</summary>
    Linger,

    /// <summary>The root helper and its one sudoers rule.</summary>
    Helper,

    /// <summary>The server part's archive sent, unpacked and made current.</summary>
    Upload,

    /// <summary>One agent's CLI by its vendor's installer (<see cref="MachineProgress.Agent" /> names it).</summary>
    Agent,

    /// <summary>The build and the packages recorded by the root helper.</summary>
    Record,

    /// <summary>The service user's key login, relay and hello with the build check.</summary>
    Verify,

    /// <summary>The server part removed by the root helper.</summary>
    Clean,

    /// <summary>The clean seen through: the server part is gone (and the account, for a full clean).</summary>
    Confirm
}
