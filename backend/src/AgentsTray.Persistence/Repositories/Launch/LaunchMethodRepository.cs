using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Persistence.Entities.Launch;

namespace AgentsTray.Persistence.Repositories.Launch;

/// <summary>launch_methods, by agent and subscription.</summary>
internal sealed class LaunchMethodRepository(AppDbContext context)
    : EntityRepository<LaunchMethodChoice, LaunchMethodKey, LaunchMethodEntity>(context), ILaunchMethodRepository
{
    protected override object[] KeyValues(LaunchMethodKey key)
    {
        return [AgentKinds.Code(key.Agent), key.AccountId];
    }

    protected override LaunchMethodKey KeyOf(LaunchMethodChoice item)
    {
        return item.Key;
    }

    protected override LaunchMethodChoice? ToItem(LaunchMethodEntity entity)
    {
        return entity.ToLaunchMethodChoice();
    }

    protected override LaunchMethodEntity ToEntity(LaunchMethodChoice item)
    {
        return LaunchMethodEntity.From(item);
    }
}
