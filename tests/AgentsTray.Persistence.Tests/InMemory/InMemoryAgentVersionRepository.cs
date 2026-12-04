using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Repositories.Versions;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryAgentVersionRepository()
    : InMemoryRepository<AgentVersionSetting, AgentKind>(setting => setting.Agent), IAgentVersionRepository;
