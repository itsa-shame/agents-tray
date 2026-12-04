using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Persistence.Repositories.Launch;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchAgentRepository()
    : InMemoryRepository<AgentLaunchDefault, AgentKind>(entry => entry.Agent), ILaunchAgentRepository;
