using Traika.Domain.Agents;
using Traika.Domain.Launch;
using Traika.Persistence.Repositories.Launch;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchAgentRepository()
    : InMemoryRepository<AgentLaunchDefault, AgentKind>(entry => entry.Agent), ILaunchAgentRepository;
