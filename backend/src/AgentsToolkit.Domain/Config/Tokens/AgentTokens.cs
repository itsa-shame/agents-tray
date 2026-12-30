namespace AgentsToolkit.Domain.Config.Tokens;

/// <summary>
///     The user's tokens for the tray's MCP server, in the order they were made (agent_tokens). A subscription has one of
///     them or none: its settings hold one entry. Immutable, compared by value.
/// </summary>
public sealed class AgentTokens : IEquatable<AgentTokens>
{
    /// <summary>More tokens than this in the settings are ignored.</summary>
    public const int MaxItems = 20;

    public static readonly AgentTokens None = new([]);

    /// <summary>
    ///     A token with a bad or a repeated id or without a name is dropped, a long name is cut, and a subscription stays
    ///     with the first token that names it.
    /// </summary>
    public AgentTokens(IEnumerable<AgentToken> items)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var taken = new HashSet<string>(StringComparer.Ordinal);
        Items = items
            .Where(token => Ids.IsAccountId(token.Id) && ids.Add(token.Id))
            .Select(token => ValueChecks.Cut(token.Name, AgentToken.MaxNameLength) is { } name
                ? token with
                {
                    Name = name, Allowed = token.Allowed.Normalized(),
                    Subscriptions = token.Subscriptions.Where(id => Ids.IsAccountId(id) && taken.Add(id)).ToList()
                }
                : null)
            .OfType<AgentToken>()
            .Take(MaxItems)
            .ToList();
    }

    public IReadOnlyList<AgentToken> Items { get; }

    public bool IsEmpty => Items.Count == 0;

    /// <summary>What at least one of the tokens allows.</summary>
    public AgentSessions Allowed => Items.Aggregate(AgentSessions.None, (all, token) => all.Or(token.Allowed));

    public bool Equals(AgentTokens? other)
    {
        return other is not null && Items.SequenceEqual(other.Items);
    }

    public AgentToken? Find(string? id)
    {
        return Items.FirstOrDefault(token => token.Id == id);
    }

    /// <summary>The token a subscription's settings hold; null when it was given none.</summary>
    public AgentToken? For(string accountId)
    {
        return Items.FirstOrDefault(token => token.Subscriptions.Contains(accountId, StringComparer.Ordinal));
    }

    /// <summary>With the token, new or changed; the subscriptions it names are taken from the others.</summary>
    public AgentTokens With(AgentToken token)
    {
        var others = Items.Select(item => item.Id == token.Id
            ? token
            : item with { Subscriptions = item.Subscriptions.Except(token.Subscriptions, StringComparer.Ordinal).ToList() });
        return new AgentTokens(Find(token.Id) is null ? [.. others, token] : others);
    }

    public AgentTokens Without(string id)
    {
        return new AgentTokens(Items.Where(token => token.Id != id));
    }

    /// <summary>
    ///     With only the subscriptions there are: a removed one's id may be given to a new one, which must not find a token
    ///     nobody gave it.
    /// </summary>
    public AgentTokens KeepingTo(IReadOnlyCollection<string> accountIds)
    {
        return new AgentTokens(Items.Select(token => token with
        {
            Subscriptions = token.Subscriptions.Where(id => accountIds.Contains(id, StringComparer.Ordinal)).ToList()
        }));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as AgentTokens);
    }

    public override int GetHashCode()
    {
        return Items.Aggregate(0, HashCode.Combine);
    }

    public static bool operator ==(AgentTokens? left, AgentTokens? right)
    {
        return left?.Equals(right) ?? right is null;
    }

    public static bool operator !=(AgentTokens? left, AgentTokens? right)
    {
        return !(left == right);
    }
}
