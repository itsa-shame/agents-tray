using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Persistence.Entities.Machines;

namespace AgentsToolkit.Persistence.Entities.Accounts;

/// <summary>
///     default_accounts: an agent's default subscription, this computer's or a server's (schema 5: the machine column, no
///     foreign key to accounts, which hold this computer's only). A default naming a subscription that is gone reads as the
///     agent's main one (<see cref="AccountsState.DefaultFor" />); removing a subscription resets it in the domain.
/// </summary>
internal sealed class DefaultAccountEntity
{
    public required string Agent { get; set; }

    public string MachineId { get; set; } = Domain.Config.Machines.MachineIds.Local;

    public required string AccountId { get; set; }

    /// <summary>The default; null for an unknown agent or a bad machine or subscription id.</summary>
    public DefaultAccount? ToDefaultAccount()
    {
        return AgentKinds.Parse(Agent) is { } agent && Ids.IsAccountId(AccountId) &&
               MachineColumn.TryRead(MachineId, out var machine)
            ? new DefaultAccount(agent, AccountId) { MachineId = machine }
            : null;
    }

    public static DefaultAccountEntity From(DefaultAccount account)
    {
        return new DefaultAccountEntity
        {
            Agent = AgentKinds.Code(account.Agent), MachineId = MachineColumn.Of(account.MachineId),
            AccountId = account.AccountId
        };
    }
}
