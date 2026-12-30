namespace AgentsToolkit.Persistence.Entities.Tokens;

/// <summary>
///     agent_token_subscriptions: a subscription of this computer a token was given. Part of its
///     <see cref="AgentTokenEntity" />, with a generated key.
/// </summary>
internal sealed class AgentTokenSubscriptionEntity
{
    public required string AccountId { get; set; }
}
