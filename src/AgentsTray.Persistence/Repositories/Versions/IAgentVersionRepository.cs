using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Persistence.Repositories.Versions;

/// <summary>The versions page's choices, by agent.</summary>
public interface IAgentVersionRepository : IRepository<AgentVersionSetting, AgentKind>;
