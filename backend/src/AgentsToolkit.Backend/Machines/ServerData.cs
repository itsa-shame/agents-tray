using AgentsToolkit.Backend.Sessions;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     What the local backend keeps of a server between its answers, all stamped with the machine: what the server
///     published (its subscriptions and own settings), its last scan with when it came, its last recent sessions (of a
///     detailed scan) and its last history. A lost connection drops the sessions and keeps the rest (docs/protocol/README.md,
///     Machines): a server that is unreachable still shows its subscriptions and their last usage, never sessions nobody
///     can act on.
/// </summary>
/// <param name="ScanReadAt">When the last scan came (this computer's clock).</param>
public sealed record ServerData(
    string MachineId,
    IReadOnlyList<Account> Accounts,
    ServerSettings? Settings,
    SessionsSnapshot? Scan,
    DateTimeOffset? ScanReadAt,
    IReadOnlyList<RecentSession> Recent,
    IReadOnlyList<RecentSession>? History)
{
    /// <summary>Whether the server published anything yet (since this backend started).</summary>
    public bool HasPublished => Settings is not null;

    public static ServerData None(string machineId)
    {
        return new ServerData(machineId, [], null, null, null, [], null);
    }

    /// <summary>What the server publishes now: its subscriptions and own settings.</summary>
    public ServerData Published(MachineState state)
    {
        return this with
        {
            Accounts = state.Accounts.Select(account => ServerStamps.Stamp(account, MachineId)).ToList(),
            Settings = new ServerSettings(MachineId, ServerStamps.Stamp(state.LaunchConfigs, MachineId),
                state.Versions)
        };
    }

    /// <summary>A scan the server answered; a detailed one also brings the recent sessions.</summary>
    public ServerData Scanned(SessionsSnapshot snapshot, DateTimeOffset at)
    {
        var stamped = snapshot with
        {
            Sessions = snapshot.Sessions.Select(session => ServerStamps.Stamp(session, MachineId)).ToList(),
            Usage = ServerStamps.Stamp(snapshot.Usage, MachineId),
            Recent = ServerStamps.Stamp(snapshot.Recent, MachineId)
        };
        return this with
        {
            Scan = stamped,
            ScanReadAt = at,
            Recent = snapshot.Detailed ? stamped.Recent : Recent
        };
    }

    /// <summary>
    ///     Whether a scan the server answered tells the clients what they would otherwise learn only at their next scan
    ///     (<c>state.changed</c>): the first answer on a link (<paramref name="before" /> null), or other agents installed
    ///     or signed in there, another main plan, a read error come or gone. Sessions and usage change with nearly every
    ///     answer and are left to the clients' own scans: a notice for them would start a scan, and so the server's next
    ///     read, without end.
    /// </summary>
    public static bool IsNews(SessionsSnapshot? before, SessionsSnapshot after)
    {
        return before is null || !before.Installed.SequenceEqual(after.Installed) ||
               !before.SignedIn.SequenceEqual(after.SignedIn) || before.MainPlan != after.MainPlan ||
               !SamePlans(before.Plans, after.Plans) || before.Error != after.Error;
    }

    private static bool SamePlans(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after)
    {
        return before.Count == after.Count &&
               before.All(plan => after.TryGetValue(plan.Key, out var other) && other == plan.Value);
    }

    public ServerData WithHistory(IReadOnlyList<RecentSession> history)
    {
        return this with { History = ServerStamps.Stamp(history, MachineId) };
    }

    /// <summary>The connection went: its sessions, recent ones and history are dropped, the rest is kept.</summary>
    public ServerData Lost()
    {
        return this with
        {
            Scan = Scan is null ? null : Scan with { Sessions = [], Recent = [] },
            Recent = [],
            History = null
        };
    }

    /// <summary>
    ///     The server's part of a scan that started at <paramref name="since" />: none before its first scan came. A part
    ///     read before <paramref name="since" />, or of a server that is not connected now, is stale; a server that is not
    ///     connected has no sessions in it.
    /// </summary>
    public ServerScanPart? ScanPart(bool connected, bool detailed, DateTimeOffset since)
    {
        if (Scan is not { } scan || ScanReadAt is not { } readAt) return null;

        var server = new ServerScan(MachineId, readAt)
        {
            Installed = scan.Installed,
            SignedIn = scan.SignedIn,
            MainPlan = scan.MainPlan,
            Plans = scan.Plans,
            Error = scan.Error,
            Stale = !connected || readAt < since
        };
        return new ServerScanPart(connected ? scan.Sessions : [], scan.Usage, connected && detailed ? Recent : [],
            server);
    }
}
