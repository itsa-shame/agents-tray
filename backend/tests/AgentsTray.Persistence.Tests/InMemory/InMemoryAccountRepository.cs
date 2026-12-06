using AgentsTray.Domain.Accounts;
using AgentsTray.Persistence.Repositories.Accounts;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryAccountRepository()
    : InMemoryRepository<Account, string>(account => account.Id), IAccountRepository;
