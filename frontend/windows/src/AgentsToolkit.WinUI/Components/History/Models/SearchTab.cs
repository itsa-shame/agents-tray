namespace AgentsToolkit.WinUI.Components.History.Models;

/// <summary>A tab of the session search: every folder (<see cref="Folder" /> null) or one project folder.</summary>
/// <param name="Count">Sessions in the tab that match the query.</param>
public sealed record SearchTab(string? Folder, string Label, int Count, bool IsSelected)
{
    /// <summary>The folder is pinned (config <c>history</c>): its tab comes right after "All" and stays without matches.</summary>
    public bool IsPinned { get; init; }
}