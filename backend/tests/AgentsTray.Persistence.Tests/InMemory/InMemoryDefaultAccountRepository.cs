using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Persistence.Repositories.Accounts;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryDefaultAccountRepository()
    : InMemoryRepository<DefaultAccount, AgentKind>(entry => entry.Agent), IDefaultAccountRepository;
