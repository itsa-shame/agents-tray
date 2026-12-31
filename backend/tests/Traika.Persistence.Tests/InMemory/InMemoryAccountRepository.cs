using Traika.Domain.Accounts;
using Traika.Persistence.Repositories.Accounts;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryAccountRepository()
    : InMemoryRepository<Account, string>(account => account.Id), IAccountRepository;
