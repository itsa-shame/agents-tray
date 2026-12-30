using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Entities.Launch;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>launch_configs with launch_arguments and launch_variables, by agent and id, in each agent's order.</summary>
internal sealed class LaunchConfigRepository(AppDbContext context)
    : OrderedEntityRepository<AgentLaunchConfig, LaunchConfigKey, LaunchConfigEntity>(context), ILaunchConfigRepository
{
    protected override object[] KeyValues(LaunchConfigKey key)
    {
        return [AgentKinds.Code(key.Agent), key.Id];
    }

    protected override LaunchConfigKey KeyOf(AgentLaunchConfig item)
    {
        return item.Key;
    }

    protected override AgentLaunchConfig? ToItem(LaunchConfigEntity entity)
    {
        return entity.ToAgentLaunchConfig();
    }

    protected override LaunchConfigEntity ToEntity(AgentLaunchConfig item)
    {
        return LaunchConfigEntity.From(item);
    }

    /// <summary>The flags and variables are replaced as a whole: their rows have generated keys.</summary>
    protected override void Overwrite(LaunchConfigEntity entity, LaunchConfigEntity written)
    {
        base.Overwrite(entity, written);
        entity.Arguments = written.Arguments;
        entity.Variables = written.Variables;
    }
}
