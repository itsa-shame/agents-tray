using Traika.Domain.Config.Tokens;

namespace Traika.Persistence.Repositories.Tokens;

/// <summary>The tokens for the tray's MCP server with their texts and subscriptions, by id, in order.</summary>
public interface IAgentTokenRepository : IOrderedRepository<StoredAgentToken, string>;
