using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Repositories.History;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryPinnedSessionRepository()
    : InMemoryRepository<PinnedSession, string>(pin => pin.Id), IPinnedSessionRepository;
