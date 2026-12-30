namespace AgentsToolkit.Domain.Sessions;

/// <summary>
///     What a scan returns: the running sessions and limits always; with <see cref="Detailed" /> also up to
///     <see cref="RecentSessions" /> recent finished sessions and <see cref="RecentFolders" /> recent folders.
/// </summary>
public sealed record SessionsQuery(bool Detailed, int RecentSessions = 5, int RecentFolders = 8)
{
    public static readonly SessionsQuery Brief = new(false);
}
