namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     The user's own SSH files, which the tray's configuration reads and never writes: the configuration it includes
///     after its own entries, and the known hosts it trusts beside its own file.
/// </summary>
/// <param name="Config">The user's configuration, as written into the tray's (ssh expands <c>~</c> itself).</param>
/// <param name="KnownHosts">The user's known hosts, as written into the tray's configuration.</param>
public sealed record SshUserFiles(string Config, string KnownHosts)
{
    /// <summary><c>~/.ssh/config</c> and <c>~/.ssh/known_hosts</c>: what ssh reads when no <c>-F</c> is given.</summary>
    public static readonly SshUserFiles Default = new("~/.ssh/config", "~/.ssh/known_hosts");
}
