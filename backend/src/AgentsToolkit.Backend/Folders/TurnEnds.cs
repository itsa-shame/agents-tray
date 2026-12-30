using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     A server's agent ending its turn, from the scans (docs/remote-agents/PLAN.md, Folders): a session of a server that
///     was working and is not now. Mutagen polls a Linux side every 10 s for files it is not yet watching, so the folder is
///     flushed then, and its history exchanged, rather than at the next round.
/// </summary>
internal sealed class TurnEnds
{
    private readonly Lock _gate = new();
    private Dictionary<(string Machine, int Pid), bool> _working = [];

    /// <summary>The (machine, folder) of each server's session whose turn ended since the last scan.</summary>
    public IReadOnlyList<(string MachineId, string Folder)> Ended(IReadOnlyList<ActiveSession> sessions)
    {
        var now = sessions.Where(session => session.MachineId is not null)
            .GroupBy(session => (session.MachineId!, session.Pid))
            .ToDictionary(group => group.Key, group => group.First());
        lock (_gate)
        {
            var ended = now.Where(entry => !entry.Value.Working && _working.GetValueOrDefault(entry.Key))
                .Select(entry => (entry.Key.Item1, entry.Value.Cwd))
                .Distinct().ToList();
            _working = now.ToDictionary(entry => entry.Key, entry => entry.Value.Working);
            return ended;
        }
    }
}
