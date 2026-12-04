using AgentsTray.Domain;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Persistence.Entities.Accounts;

/// <summary>
///     default_accounts: an agent's default subscription. Removing the subscription removes the row (cascade), and the
///     agent's main one is the default again.
/// </summary>
internal sealed class DefaultAccountEntity
{
    public required string Agent { get; set; }

    public required string AccountId { get; set; }

    /// <summary>The default; null for an unknown agent or a bad subscription id.</summary>
    public DefaultAccount? ToDefaultAccount()
    {
        return AgentKinds.Parse(Agent) is { } agent && Ids.IsAccountId(AccountId)
            ? new DefaultAccount(agent, AccountId)
            : null;
    }

    public static DefaultAccountEntity From(DefaultAccount account)
    {
        return new DefaultAccountEntity { Agent = AgentKinds.Code(account.Agent), AccountId = account.AccountId };
    }
}
