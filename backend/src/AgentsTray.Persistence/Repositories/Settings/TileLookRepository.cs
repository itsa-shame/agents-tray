using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Entities.Machines;
using AgentsTray.Persistence.Entities.Settings;

namespace AgentsTray.Persistence.Repositories.Settings;

/// <summary>tile_looks, by subscription key (machine and id).</summary>
internal sealed class TileLookRepository(AppDbContext context)
    : EntityRepository<AccountTileLook, string, TileLookEntity>(context), ITileLookRepository
{
    protected override object[] KeyValues(string key)
    {
        var split = SubscriptionKeys.Split(key) ?? throw new ArgumentException($"Not a subscription key: {key}", nameof(key));
        return [MachineColumn.Of(split.MachineId), split.AccountId];
    }

    protected override string KeyOf(AccountTileLook item)
    {
        return item.Key;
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
