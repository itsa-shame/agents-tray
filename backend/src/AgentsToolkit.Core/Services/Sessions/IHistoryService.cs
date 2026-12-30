using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions;

/// <summary>
///     The finished sessions of every agent read: the newest for the card's Recent, all of them for the search, and the
///     folders agents were started in lately. Pins and the project folders' order are settings (ISettingsService).
/// </summary>
public interface IHistoryService
{
    /// <summary>The newest finished sessions not running in <paramref name="snapshot" />, at most <paramref name="max" />.</summary>
    IReadOnlyList<RecentSession> Recent(SessionsScan snapshot, int max);

    /// <summary>The folders agents were started in lately, then those of <paramref name="recent" />; existing ones only.</summary>
    IReadOnlyList<string> RecentFolders(SessionsScan snapshot, IReadOnlyList<RecentSession> recent, int max);

    /// <summary>
    ///     Every finished session (newest first, without <paramref name="excludeIds" />), at most <paramref name="max" /> per
    ///     agent. Runs on a background thread.
    /// </summary>
    IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max);
}