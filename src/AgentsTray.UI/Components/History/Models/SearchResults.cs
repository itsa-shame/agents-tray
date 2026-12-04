using AgentsTray.Core.Services.Sessions.Models;

namespace AgentsTray.UI.Components.History.Models;

/// <summary>What the session search shows for a query, a tab and a page.</summary>
/// <param name="Results">The selected tab's matches on the page, newest first.</param>
/// <param name="Total">Every match of the selected tab.</param>
public sealed record SearchResults(IReadOnlyList<SearchTab> Tabs, IReadOnlyList<RecentSession> Results, int Total)
{
    /// <summary>The page shown (0-based; a page past the end shows the last).</summary>
    public int Page { get; init; }

    public int PageCount { get; init; } = 1;
}