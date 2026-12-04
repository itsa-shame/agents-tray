using AgentsTray.Core.Services.Installations.Models;

namespace AgentsTray.UI.Components.Settings.Models;

/// <summary>Where the agent's version list stands: fetched (with when), loading, or failed.</summary>
public sealed record FeedView(AgentFeed? Feed, bool Loading, string? Error)
{
    public static readonly FeedView None = new(null, false, null);
}