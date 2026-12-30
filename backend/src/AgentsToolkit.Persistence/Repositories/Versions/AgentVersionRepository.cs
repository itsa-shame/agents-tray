using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Entities.Versions;

namespace AgentsToolkit.Persistence.Repositories.Versions;

/// <summary>agent_versions, by agent.</summary>
internal sealed class AgentVersionRepository(AppDbContext context)
    : EntityRepository<AgentVersionSetting, AgentKind, AgentVersionEntity>(context), IAgentVersionRepository
{
    protected override object[] KeyValues(AgentKind key)
    {
        return [AgentKinds.Code(key)];
    }

    protected override AgentKind KeyOf(AgentVersionSetting item)
    {
        return item.Agent;
    }

    protected override AgentVersionSetting? ToItem(AgentVersionEntity entity)
    {
        return entity.ToAgentVersionSetting();
    }

    protected override AgentVersionEntity ToEntity(AgentVersionSetting item)
    {
        return AgentVersionEntity.From(item);
    }
}
