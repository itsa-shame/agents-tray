using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Entities.Launch;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>launch_choices, by agent and subscription.</summary>
internal sealed class LaunchChoiceRepository(AppDbContext context)
    : EntityRepository<LaunchConfigChoice, LaunchConfigChoiceKey, LaunchChoiceEntity>(context), ILaunchChoiceRepository
{
    protected override object[] KeyValues(LaunchConfigChoiceKey key)
    {
        return [AgentKinds.Code(key.Agent), key.AccountId];
    }

    protected override LaunchConfigChoiceKey KeyOf(LaunchConfigChoice item)
    {
        return item.Key;
    }

    protected override LaunchConfigChoice? ToItem(LaunchChoiceEntity entity)
    {
        return entity.ToLaunchConfigChoice();
    }

    protected override LaunchChoiceEntity ToEntity(LaunchConfigChoice item)
    {
        return LaunchChoiceEntity.From(item);
    }
}
