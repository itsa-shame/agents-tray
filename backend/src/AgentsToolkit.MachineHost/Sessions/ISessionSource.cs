using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.MachineHost.Sessions;

/// <summary>Where the sessions API reads from: this machine's agents, or the made-up ones of a screenshot run.</summary>
public interface ISessionSource
{
    SessionsSnapshot Scan(SessionsQuery query);

    IReadOnlyList<RecentSession> History(IReadOnlyCollection<string> excludeIds, int max);

    IReadOnlyList<string> RecentFolders(int max);

    /// <summary>Prunes old status records and launch markers (once at the start).</summary>
    void Housekeeping();
}
