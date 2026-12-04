using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Persistence.Entities.Accounts;

namespace AgentsTray.Persistence.Repositories.Accounts;

/// <summary>default_accounts, by agent.</summary>
internal sealed class DefaultAccountRepository(AppDbContext context)
    : EntityRepository<DefaultAccount, AgentKind, DefaultAccountEntity>(context), IDefaultAccountRepository
{
    protected override object[] KeyValues(AgentKind key)
    {
        return [AgentKinds.Code(key)];
    }

    protected override AgentKind KeyOf(DefaultAccount item)
    {
        return item.Agent;
    }

    protected override DefaultAccount? ToItem(DefaultAccountEntity entity)
    {
        return entity.ToDefaultAccount();
    }

    protected override DefaultAccountEntity ToEntity(DefaultAccount item)
    {
        return DefaultAccountEntity.From(item);
    }
}
