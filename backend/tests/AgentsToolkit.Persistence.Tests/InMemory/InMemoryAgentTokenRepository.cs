using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Persistence.Repositories.Tokens;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryAgentTokenRepository()
    : InMemoryRepository<StoredAgentToken, string>(token => token.Token.Id), IAgentTokenRepository;
