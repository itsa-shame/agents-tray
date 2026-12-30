using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Repositories.Versions;

/// <summary>The versions page's choices, by agent.</summary>
public interface IAgentVersionRepository : IRepository<AgentVersionSetting, AgentKind>;
