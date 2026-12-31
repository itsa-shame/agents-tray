using Traika.Domain.Config;
using Traika.Persistence.Repositories.History;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryPinnedSessionRepository()
    : InMemoryRepository<PinnedSession, string>(pin => pin.Id), IPinnedSessionRepository;
