using Traika.Domain.Accounts;
using Traika.Domain.Agents;
using Traika.Persistence.Entities.Accounts;

namespace Traika.Persistence.Repositories.Accounts;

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
