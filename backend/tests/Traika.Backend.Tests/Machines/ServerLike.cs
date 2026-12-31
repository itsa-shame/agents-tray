using Traika.Domain.Agents;
using Traika.Domain.Sessions;
using Traika.MachineHost;
using Traika.MachineHost.Local;

namespace Traika.Backend.Tests.Machines;

/// <summary>
///     The made-up machine answering as a server would for stage R5: its Codex session runs in the tray's tmux under a
///     launch (a server names that from the session's runner), and its copies of folders live under
///     <see cref="Projects" />.
/// </summary>
internal static class ServerLike
{
    public const string Projects = "/home/traika/projects/";

    public static IMachineHost Of(LocalMachineHost machine, string launch)
    {
        return machine with { Scans = new Launched(machine.Scans, launch) };
    }

    private sealed class Launched(IMachineScans scans, string launch) : IMachineScans
    {
        public async Task<SessionsSnapshot> ScanAsync(SessionsQuery query, CancellationToken cancel)
        {
            var scan = await scans.ScanAsync(query, cancel);
            return scan with
            {
                Sessions = scan.Sessions
                    .Select(session => session.Agent == AgentKind.Codex ? session with { Launch = launch } : session)
                    .ToList()
            };
        }

        public Task<IReadOnlyList<RecentSession>> HistoryAsync(IReadOnlyCollection<string> excludeIds, int max,
            CancellationToken cancel)
        {
            return scans.HistoryAsync(excludeIds, max, cancel);
        }
    }
}
