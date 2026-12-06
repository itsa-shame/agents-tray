using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Repositories.Settings;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryTileLookRepository()
    : InMemoryRepository<AccountTileLook, string>(look => look.AccountId), ITileLookRepository;
