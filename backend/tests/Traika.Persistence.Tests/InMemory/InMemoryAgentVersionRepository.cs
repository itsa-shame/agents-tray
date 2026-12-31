using Traika.Domain.Agents;
using Traika.Domain.Config;
using Traika.Persistence.Repositories.Versions;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryAgentVersionRepository()
    : InMemoryRepository<AgentVersionSetting, AgentKind>(setting => setting.Agent), IAgentVersionRepository;
