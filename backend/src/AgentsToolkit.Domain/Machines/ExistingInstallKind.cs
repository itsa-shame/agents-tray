namespace AgentsToolkit.Domain.Machines;

/// <summary>
///     What the server part found on a server is to this tray (docs/remote-agents/PLAN.md, decision 20): set up again in
///     place when it is this tray install's, cleaned otherwise.
/// </summary>
public enum ExistingInstallKind
{
    /// <summary>This tray install's, of this tray's build: setting up again repairs it in place.</summary>
    Current,

    /// <summary>This tray install's, of another build that is not newer: setting up again updates it in place.</summary>
    Older,

    /// <summary>This tray install's, of a newer build than this tray: only a clean is offered.</summary>
    Newer,

    /// <summary>This tray install's, its setup cut short (no build recorded yet): setting up again finishes it.</summary>
    Incomplete,

    /// <summary>Another tray install's: only a clean is offered (two installs writing one server part would corrupt it).</summary>
    Foreign,

    /// <summary>An install record that does not read: only a clean is offered.</summary>
    Broken
}
