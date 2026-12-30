using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Persistence.Entities.Launch;
using AgentsToolkit.Persistence.Entities.Machines;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>launch_methods, by agent and subscription key (machine and id).</summary>
internal sealed class LaunchMethodRepository(AppDbContext context)
    : EntityRepository<LaunchMethodChoice, LaunchMethodKey, LaunchMethodEntity>(context), ILaunchMethodRepository
{
    protected override object[] KeyValues(LaunchMethodKey key)
    {
        var split = SubscriptionKeys.Split(key.AccountId)
                    ?? throw new ArgumentException($"Not a subscription key: {key.AccountId}", nameof(key));
        return [AgentKinds.Code(key.Agent), MachineColumn.Of(split.MachineId), split.AccountId];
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
