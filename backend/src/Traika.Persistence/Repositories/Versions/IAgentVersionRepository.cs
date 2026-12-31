using Traika.Domain.Agents;
using Traika.Domain.Config;

namespace Traika.Persistence.Repositories.Versions;

/// <summary>The versions page's choices, by agent.</summary>
public interface IAgentVersionRepository : IRepository<AgentVersionSetting, AgentKind>;
