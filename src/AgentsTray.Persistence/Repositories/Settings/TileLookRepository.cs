using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Entities.Settings;

namespace AgentsTray.Persistence.Repositories.Settings;

/// <summary>tile_looks, by subscription id.</summary>
internal sealed class TileLookRepository(AppDbContext context)
    : EntityRepository<AccountTileLook, string, TileLookEntity>(context), ITileLookRepository
{
    protected override object[] KeyValues(string key)
    {
        return [key];
    }

    protected override string KeyOf(AccountTileLook item)
    {
        return item.AccountId;
    }

    protected override AccountTileLook? ToItem(TileLookEntity entity)
    {
        return entity.ToAccountTileLook();
    }

    protected override TileLookEntity ToEntity(AccountTileLook item)
    {
        return TileLookEntity.From(item);
    }
}
