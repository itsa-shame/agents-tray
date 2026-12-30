using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Installations;

/// <summary>One agent's version list and when it was fetched.</summary>
public sealed record AgentFeed(AgentKind Agent, VersionList List, DateTimeOffset FetchedAt)
{
    /// <summary>How long a fetched list is used before it is fetched again.</summary>
    public static readonly TimeSpan FreshFor = TimeSpan.FromHours(1);

    public bool IsFresh(DateTimeOffset now)
    {
        return now - FetchedAt < FreshFor;
    }
}
