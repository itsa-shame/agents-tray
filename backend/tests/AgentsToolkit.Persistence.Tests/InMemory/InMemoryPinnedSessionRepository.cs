using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories.History;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryPinnedSessionRepository()
    : InMemoryRepository<PinnedSession, string>(pin => pin.Id), IPinnedSessionRepository;
