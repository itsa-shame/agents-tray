using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Entities.Launch;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>launch_agents, by agent.</summary>
internal sealed class LaunchAgentRepository(AppDbContext context)
    : EntityRepository<AgentLaunchDefault, AgentKind, LaunchAgentEntity>(context), ILaunchAgentRepository
{
    protected override object[] KeyValues(AgentKind key)
    {
        return [AgentKinds.Code(key)];
    }

    protected override AgentKind KeyOf(AgentLaunchDefault item)
    {
        return item.Agent;
    }

    protected override AgentLaunchDefault? ToItem(LaunchAgentEntity entity)
    {
        return entity.ToAgentLaunchDefault();
    }

    protected override LaunchAgentEntity ToEntity(AgentLaunchDefault item)
    {
        return LaunchAgentEntity.From(item);
    }
}
