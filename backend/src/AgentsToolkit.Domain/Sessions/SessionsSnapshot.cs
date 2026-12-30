using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Sessions;

/// <summary>
///     One scan of every agent as a client shows it: the running sessions (or why they could not be read), each
///     subscription's limits, the agents installed and signed in; with <see cref="Detailed" /> also the recent finished
///     sessions and folders (the open card's Recent and folder menus). The local backend's answer holds every connected
///     server's sessions and limits too (stamped with the machine, <see cref="Usage" /> by the subscription's key) and the
///     servers' own parts (<see cref="Servers" />); <see cref="Installed" />, <see cref="SignedIn" />,
///     <see cref="MainPlan" />, <see cref="Error" /> and <see cref="RecentFolders" /> are this computer's.
/// </summary>
public sealed record SessionsSnapshot(
    IReadOnlyList<ActiveSession> Sessions,
    string? Error,
    IReadOnlyDictionary<string, AccountUsage> Usage,
    string? MainPlan,
    IReadOnlyList<RecentSession> Recent,
    IReadOnlyList<string> RecentFolders,
    bool Detailed,
    DateTimeOffset Now)
{
    /// <summary>The agents the scan read (installed, or Claude either way).</summary>
    public IReadOnlyList<AgentKind> Installed { get; init; } = [AgentKind.Claude];

    public IReadOnlyList<AgentKind> SignedIn { get; init; } = [AgentKind.Claude];

    /// <summary>
    ///     This computer's signed-in Claude subscriptions in folders of their own, by id, with their plan ("" when the
    ///     folder does not tell it); one not listed is not signed in. A server's are in its part.
    /// </summary>
    public IReadOnlyDictionary<string, string> Plans { get; init; } = new Dictionary<string, string>();

    /// <summary>Each server's part of the scan, in the order the servers were added.</summary>
    public IReadOnlyList<ServerScan> Servers { get; init; } = [];

    /// <summary>
    ///     Whether any agent finds its executable, here or on a server in the scan: without one the card offers the
    ///     Installations page.
    /// </summary>
    public bool AnyAgent => Installed.Count > 0 || Servers.Any(server => server.Installed.Count > 0);

    /// <summary>The server's part; null for this computer and for a server not in the scan.</summary>
    public ServerScan? ServerOf(string? machineId)
    {
        return MachineIds.IsLocal(machineId) ? null : Servers.FirstOrDefault(server => server.MachineId == machineId);
    }

    /// <summary>The agents installed on <paramref name="machineId" /> (null = this computer; none for a server not in the scan).</summary>
    public IReadOnlyList<AgentKind> InstalledOn(string? machineId)
    {
        return MachineIds.IsLocal(machineId) ? Installed : ServerOf(machineId)?.Installed ?? [];
    }

    public IReadOnlyList<AgentKind> SignedInOn(string? machineId)
    {
        return MachineIds.IsLocal(machineId) ? SignedIn : ServerOf(machineId)?.SignedIn ?? [];
    }

    /// <summary>The subscription's limits, by its key.</summary>
    public AccountUsage? UsageOf(Account account)
    {
        return Usage.GetValueOrDefault(account.Key);
    }

    /// <summary>
    ///     A Claude subscription in a folder of its own: its plan when it is signed in ("" when the folder does not tell
    ///     it), null when it is not (or its server is not in the scan).
    /// </summary>
    public string? FolderPlanOf(Account account)
    {
        var plans = MachineIds.IsLocal(account.MachineId) ? Plans : ServerOf(account.MachineId)?.Plans;
        return plans?.GetValueOrDefault(account.Id);
    }

    /// <summary>The plan of a main Claude subscription: this computer's from <see cref="MainPlan" />, a server's from its part.</summary>
    public string? MainPlanOf(string? machineId)
    {
        return MachineIds.IsLocal(machineId) ? MainPlan : ServerOf(machineId)?.MainPlan;
    }
}
