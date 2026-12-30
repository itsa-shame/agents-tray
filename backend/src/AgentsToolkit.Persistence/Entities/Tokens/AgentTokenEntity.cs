using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;

namespace AgentsToolkit.Persistence.Entities.Tokens;

/// <summary>
///     agent_tokens: a token for the tray's MCP server with its text, in the order by <see cref="Position" />; the
///     subscriptions it was given are rows of their own (agent_token_subscriptions), read and written with it.
/// </summary>
internal sealed class AgentTokenEntity : IPositionedEntity
{
    public required string TokenId { get; set; }

    public int Position { get; set; }

    public required string Name { get; set; }

    public required string Secret { get; set; }

    public bool OpenSessions { get; set; }

    public bool SendPrompts { get; set; }

    public bool RunHeadless { get; set; }

    /// <summary>The skill goes with the token (schema 15); false for the rows of before.</summary>
    public bool Skill { get; set; }

    public List<AgentTokenSubscriptionEntity> Subscriptions { get; set; } = [];

    /// <summary>
    ///     The token; null for one without a text, which nobody could use. What else is not valid
    ///     <see cref="AgentTokens" /> drops.
    /// </summary>
    public StoredAgentToken? ToStoredAgentToken()
    {
        return Secret.Length == 0
            ? null
            : new StoredAgentToken(
                new AgentToken(TokenId, Name, new AgentSessions(OpenSessions, RunHeadless, SendPrompts),
                    Subscriptions.Select(subscription => subscription.AccountId).Order(StringComparer.Ordinal).ToList(), Skill),
                Secret);
    }

    public static AgentTokenEntity From(StoredAgentToken stored)
    {
        return new AgentTokenEntity
        {
            TokenId = stored.Token.Id,
            Name = stored.Token.Name,
            Secret = stored.Secret,
            OpenSessions = stored.Token.Allowed.Open,
            SendPrompts = stored.Token.Allowed.Send,
            RunHeadless = stored.Token.Allowed.Headless,
            Skill = stored.Token.Skill,
            Subscriptions = stored.Token.Subscriptions
                .Select(id => new AgentTokenSubscriptionEntity { AccountId = id }).ToList()
        };
    }
}
