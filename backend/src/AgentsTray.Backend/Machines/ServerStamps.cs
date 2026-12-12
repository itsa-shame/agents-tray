using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     A server's answers as the local backend passes them on: what belongs to the server stamped with its machine id (a
///     server's backend leaves it out, being its own machine), and what a client sends about it unstamped again before it
///     goes to the server.
/// </summary>
public static class ServerStamps
{
    public static Account Stamp(Account account, string machineId)
    {
        return account with { MachineId = machineId, ProtectedToken = null };
    }

    public static AccountsChange Stamp(AccountsChange change, string machineId)
    {
        return change.Value is { } value
            ? change with { Value = value with { Accounts = value.Accounts.Select(a => Stamp(a, machineId)).ToList() } }
            : change;
    }

    public static ActiveSession Stamp(ActiveSession session, string machineId)
    {
        return session with { MachineId = machineId };
    }

    public static RecentSession Stamp(RecentSession session, string machineId)
    {
        return session with { MachineId = machineId };
    }

    public static IReadOnlyList<RecentSession> Stamp(IEnumerable<RecentSession> sessions, string machineId)
    {
        return sessions.Select(session => Stamp(session, machineId)).ToList();
    }

    /// <summary>The usage stamped and keyed by the subscription's key (<see cref="SubscriptionKeys" />).</summary>
    public static IReadOnlyDictionary<string, AccountUsage> Stamp(IReadOnlyDictionary<string, AccountUsage> usage,
        string machineId)
    {
        return usage.Values.Select(entry => entry with { MachineId = machineId })
            .DistinctBy(entry => entry.AccountId)
            .ToDictionary(entry => SubscriptionKeys.Of(machineId, entry.AccountId), StringComparer.Ordinal);
    }

    public static AgentInstall Stamp(AgentInstall install, string machineId)
    {
        return install with { MachineId = machineId };
    }

    public static AgentInstalls Stamp(AgentInstalls installs, string machineId)
    {
        return installs with
        {
            MachineId = machineId,
            Installs = installs.Installs.Select(install => Stamp(install, machineId)).ToList()
        };
    }

    public static VersionsSnapshot Stamp(VersionsSnapshot snapshot, string machineId)
    {
        return snapshot with { Installs = snapshot.Installs.Select(installs => Stamp(installs, machineId)).ToList() };
    }

    /// <summary>Each agent's configurations stamped with the machine whose agent they launch.</summary>
    public static LaunchConfigs Stamp(LaunchConfigs configs, string machineId)
    {
        return configs.Agents.Aggregate(LaunchConfigs.None,
            (stamped, entry) => stamped.With(entry.Key, entry.Value with { MachineId = machineId }));
    }

    /// <summary>An install as the server knows it: without the machine id, which names the server itself.</summary>
    public static AgentInstall Unstamp(AgentInstall install)
    {
        return install with { MachineId = null };
    }

    public static SessionStop Unstamp(SessionStop stop)
    {
        return stop with { MachineId = null };
    }
}
