using Traika.Domain.Config;
using Traika.Persistence.Repositories.Settings;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryTileLookRepository()
    : InMemoryRepository<AccountTileLook, string>(look => look.AccountId), ITileLookRepository;
