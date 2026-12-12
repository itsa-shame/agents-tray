using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Persistence.Entities.Launch;
using AgentsTray.Persistence.Entities.Machines;

namespace AgentsTray.Persistence.Repositories.Launch;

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
