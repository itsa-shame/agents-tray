using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Accounts;

/// <summary>
///     How a setting names a subscription across machines (protocol 4, docs/protocol/README.md, Machines): its id on this
///     computer, <c>&lt;machineId&gt;/&lt;id&gt;</c> on a server. A subscription's id is unique only within its machine (a
///     server's main Claude subscription is <c>main</c> too), so the tile looks, the launch-method choices, the default
///     subscriptions and a scan's usage are keyed by this. This computer's keys are the ids themselves: what was stored
///     before there were servers keeps its meaning. Neither kind of id can hold the separator.
/// </summary>
public static class SubscriptionKeys
{
    public const char Separator = '/';

    /// <summary>The key of the subscription <paramref name="accountId" /> on <paramref name="machineId" /> (null = this computer).</summary>
    public static string Of(string? machineId, string accountId)
    {
        return MachineIds.IsLocal(machineId) ? accountId : machineId + Separator + accountId;
    }

    public static string Of(Account account)
    {
        return Of(account.MachineId, account.Id);
    }

    /// <summary>The machine (null = this computer) and the subscription a key names; null when it is not a key.</summary>
    public static SubscriptionKey? Split(string? key)
    {
        if (key is null) return null;

        var separator = key.IndexOf(Separator);
        if (separator < 0) return Ids.IsAccountId(key) ? new SubscriptionKey(null, key) : null;

        var machine = key[..separator];
        var account = key[(separator + 1)..];
        return MachineIds.IsServerId(machine) && Ids.IsAccountId(account) ? new SubscriptionKey(machine, account) : null;
    }

    public static bool IsKey(string? key)
    {
        return Split(key) is not null;
    }

    /// <summary>Whether the key names a subscription of <paramref name="machineId" /> (null = this computer).</summary>
    public static bool IsOn(string key, string? machineId)
    {
        return Split(key) is { } split && (MachineIds.IsLocal(machineId)
            ? split.MachineId is null
            : split.MachineId == machineId);
    }
}
