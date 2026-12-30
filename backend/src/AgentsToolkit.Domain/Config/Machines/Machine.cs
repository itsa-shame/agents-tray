namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>
///     A machine agents run on: this computer (<see cref="MachineIds.Local" />: always there, never stored), or a Debian
///     or Ubuntu server added in the settings and reached over SSH (docs/remote-agents/PLAN.md). What belongs to a machine
///     carries its id (sessions, subscriptions, installs, launch configurations, usage); on the wire an absent id is this
///     computer.
/// </summary>
/// <param name="Name">What the settings call it: this computer's host name, a server's name as it was given.</param>
public sealed record Machine(string Id, string Name)
{
    /// <summary>How the tray reaches the server; null for this computer.</summary>
    public SshEndpoint? Endpoint { get; init; }

    /// <summary>
    ///     The build of the server part last found on the server (<c>&lt;Version&gt;+&lt;commit&gt;</c>, as a backend
    ///     names its build); null while none is known, and for this computer.
    /// </summary>
    public string? KnownBuild { get; init; }

    /// <summary>
    ///     How the local backend's link to the server stands (<c>machines.list</c>, <c>machines.changed</c>); null for this
    ///     computer, and never stored.
    /// </summary>
    public Domain.Machines.MachineConnection? Connection { get; init; }

    /// <summary>
    ///     The server's part of the shared memory as it last answered (<c>machines.list</c>, <c>machines.changed</c>);
    ///     null for this computer, before a server's first answer, and never stored.
    /// </summary>
    public Memory.MachineMemory? Memory { get; init; }

    public bool IsLocal => MachineIds.IsLocal(Id);

    /// <summary>The longest name a machine may have (the tiles and the settings show it whole).</summary>
    public const int MaxNameLength = 40;

    /// <summary>The longest known build kept (a version and a commit fit many times).</summary>
    public const int MaxBuildLength = 100;

    /// <summary>
    ///     A server's name as it is stored: trimmed, 1 to <see cref="MaxNameLength" /> long, one line; null for a name that
    ///     is not one (empty, too long, a line break or another control character in it). Setup and a rename take it.
    /// </summary>
    public static string? CheckedName(string? name)
    {
        return ValueChecks.Trimmed(name, MaxNameLength) is { } trimmed && !trimmed.Any(char.IsControl) ? trimmed : null;
    }

    /// <summary>This computer, by its host name.</summary>
    public static Machine Local(string name)
    {
        return new Machine(MachineIds.Local, name);
    }

    /// <summary>A server reached at <paramref name="endpoint" />.</summary>
    public static Machine Server(string id, string name, SshEndpoint endpoint, string? knownBuild = null)
    {
        return new Machine(id, name) { Endpoint = endpoint, KnownBuild = knownBuild };
    }
}
