using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Persistence.Entities.Tokens;

namespace AgentsToolkit.Persistence.Repositories.Tokens;

/// <summary>agent_tokens with agent_token_subscriptions, by token id.</summary>
internal sealed class AgentTokenRepository(AppDbContext context)
    : OrderedEntityRepository<StoredAgentToken, string, AgentTokenEntity>(context), IAgentTokenRepository
{
    protected override object[] KeyValues(string key)
    {
        return [key];
    }

    protected override string KeyOf(StoredAgentToken item)
    {
        return item.Token.Id;
    }

    protected override StoredAgentToken? ToItem(AgentTokenEntity entity)
    {
        return entity.ToStoredAgentToken();
    }

    protected override AgentTokenEntity ToEntity(StoredAgentToken item)
    {
        return AgentTokenEntity.From(item);
    }

    /// <summary>The subscriptions are replaced as a whole: their rows have generated keys.</summary>
    protected override void Overwrite(AgentTokenEntity entity, AgentTokenEntity written)
    {
        base.Overwrite(entity, written);
        entity.Subscriptions = written.Subscriptions;
    }
}
