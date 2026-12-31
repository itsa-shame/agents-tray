using Traika.Domain.Accounts;
using Traika.Domain.Agents;
using Traika.Persistence.Repositories.Accounts;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryDefaultAccountRepository()
    : InMemoryRepository<DefaultAccount, AgentKind>(entry => entry.Agent), IDefaultAccountRepository;
