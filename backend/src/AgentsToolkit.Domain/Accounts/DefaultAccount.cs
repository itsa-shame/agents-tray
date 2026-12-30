using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Accounts;

/// <summary>
///     An agent's default subscription (<see cref="AccountsState.DefaultFor" />): the local user's choice, which may be a
///     server's subscription (<see cref="MachineId" />; null = this computer's).
/// </summary>
public sealed record DefaultAccount(AgentKind Agent, string AccountId)
{
    public string? MachineId { get; init; }

    /// <summary>The default as a key (<see cref="SubscriptionKeys" />).</summary>
    public string Key => SubscriptionKeys.Of(MachineId, AccountId);

    /// <summary>The default an agent's key names; null when it is not a key.</summary>
    public static DefaultAccount? Of(AgentKind agent, string key)
    {
        return SubscriptionKeys.Split(key) is { } split
            ? new DefaultAccount(agent, split.AccountId) { MachineId = split.MachineId }
            : null;
    }
}
