using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Persistence.Repositories.Accounts;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryDefaultAccountRepository()
    : InMemoryRepository<DefaultAccount, AgentKind>(entry => entry.Agent), IDefaultAccountRepository;
