using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>One agent's version list and when it was fetched.</summary>
public sealed record AgentFeed(AgentKind Agent, VersionList List, DateTimeOffset FetchedAt);