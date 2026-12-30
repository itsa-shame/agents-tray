using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories.Versions;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryAgentVersionRepository()
    : InMemoryRepository<AgentVersionSetting, AgentKind>(setting => setting.Agent), IAgentVersionRepository;
