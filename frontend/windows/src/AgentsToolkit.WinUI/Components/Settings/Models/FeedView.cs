using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>Where the agent's version list stands: fetched (with when), loading, or failed.</summary>
public sealed record FeedView(AgentFeed? Feed, bool Loading, string? Error)
{
    public static readonly FeedView None = new(null, false, null);
}