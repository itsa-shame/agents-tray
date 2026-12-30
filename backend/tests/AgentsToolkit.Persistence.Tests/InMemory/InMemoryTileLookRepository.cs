using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories.Settings;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryTileLookRepository()
    : InMemoryRepository<AccountTileLook, string>(look => look.AccountId), ITileLookRepository;
