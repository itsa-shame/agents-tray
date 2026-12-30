using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Repositories.Launch;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchAgentRepository()
    : InMemoryRepository<AgentLaunchDefault, AgentKind>(entry => entry.Agent), ILaunchAgentRepository;
