using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Persistence.Entities.Accounts;

namespace AgentsToolkit.Persistence.Repositories.Accounts;

/// <summary>accounts, by id, in order.</summary>
internal sealed class AccountRepository(AppDbContext context)
    : OrderedEntityRepository<Account, string, AccountEntity>(context), IAccountRepository
{
    protected override object[] KeyValues(string key)
    {
        return [key];
    }

    protected override string KeyOf(Account item)
    {
        return item.Id;
    }

    protected override Account? ToItem(AccountEntity entity)
    {
        return entity.ToAccount();
    }

    protected override AccountEntity ToEntity(Account item)
    {
        return AccountEntity.From(item);
    }
}
