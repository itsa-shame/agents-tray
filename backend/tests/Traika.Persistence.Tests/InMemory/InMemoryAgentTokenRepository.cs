using Traika.Domain.Config.Tokens;
using Traika.Persistence.Repositories.Tokens;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryAgentTokenRepository()
    : InMemoryRepository<StoredAgentToken, string>(token => token.Token.Id), IAgentTokenRepository;
