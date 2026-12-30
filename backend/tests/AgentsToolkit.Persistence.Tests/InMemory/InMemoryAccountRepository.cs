using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Persistence.Repositories.Accounts;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryAccountRepository()
    : InMemoryRepository<Account, string>(account => account.Id), IAccountRepository;
