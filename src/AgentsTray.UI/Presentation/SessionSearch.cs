using System.Globalization;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.UI.Presentation;

/// <summary>A tab of the session search: every folder (<see cref="Folder" /> null) or one project folder.</summary>
/// <param name="Count">Sessions in the tab that match the query.</param>
public sealed record SearchTab(string? Folder, string Label, int Count, bool IsSelected)
{
    /// <summary>The folder is pinned (config <c>history</c>): its tab comes right after "All" and stays without matches.</summary>
    public bool IsPinned { get; init; }
}

/// <summary>What the session search shows for a query, a tab and a page.</summary>
/// <param name="Results">The selected tab's matches on the page, newest first.</param>
/// <param name="Total">Every match of the selected tab.</param>
public sealed record SearchView(IReadOnlyList<SearchTab> Tabs, IReadOnlyList<RecentSession> Results, int Total)
{
    /// <summary>The page shown (0-based; a page past the end shows the last).</summary>
    public int Page { get; init; }

    public int PageCount { get; init; } = 1;
}

/// <summary>
///     Searches finished sessions: every term of the query must appear (case and accents ignored) in
///     the title, the folder, the prompts or the agent's name. Tabs are the project folders: the pinned ones right after
///     "All" in pin order (shown even without matches), then the others by their newest session, hidden without matches
///     unless selected. A hidden folder leaves the history with its sessions. The selected tab's matches come in pages.
/// </summary>
public static class SessionSearch
{
    private const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
    private static readonly CompareInfo Compare = CultureInfo.InvariantCulture.CompareInfo;
    private static readonly StringComparer FolderComparer = StringComparer.OrdinalIgnoreCase;

    public static IReadOnlyList<string> Terms(string? query)
    {
        return string.IsNullOrWhiteSpace(query)
            ? []
            : query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }

    public static bool Matches(RecentSession session, IReadOnlyList<string> terms)
    {
        return terms.All(term => Contains(session.Title, term) || Contains(session.Cwd, term) ||
                                 Contains(session.PromptText, term)
                                 || Contains(AgentKinds.DisplayName(session.Agent), term));
    }

    /// <param name="folder">The selected tab's folder; null selects every folder.</param>
    /// <param name="pageSize">Results per page.</param>
    /// <param name="allLabel">The label of the tab with every folder.</param>
    /// <param name="page">The page to show (0-based).</param>
    /// <param name="folders">The pinned and hidden project folders.</param>
    public static SearchView View(IReadOnlyList<RecentSession> sessions, string? query, string? folder, int pageSize,
        string allLabel,
        int page = 0, HistoryFolders? folders = null)
    {
        folders ??= HistoryFolders.None;
        var visible = sessions.Where(session => !folders.IsHidden(session.Cwd)).ToList();
        var selected = folder is null || folders.IsHidden(folder) ? null : Key(folder);
        var terms = Terms(query);
        var matches = visible.Where(session => Matches(session, terms)).ToList();
        var counts = matches.GroupBy(session => Key(session.Cwd), FolderComparer)
            .ToDictionary(g => g.Key, g => g.Count(), FolderComparer);
        var all = Folders(visible);
        var pinned = folders.Pinned
            .Select(pin => all.FirstOrDefault(tab => FolderComparer.Equals(tab.Key, Key(pin))))
            .OfType<FolderTab>()
            .ToList();
        var tabs = new List<SearchTab> { new(null, allLabel, matches.Count, selected is null) };
        tabs.AddRange(pinned.Select(f => Tab(f, counts, selected) with { IsPinned = true }));
        tabs.AddRange(all
            .Where(f => !pinned.Contains(f) && (counts.ContainsKey(f.Key) || FolderComparer.Equals(f.Key, selected)))
            .Select(f => Tab(f, counts, selected)));
        var shown = matches
            .Where(session => selected is null || FolderComparer.Equals(Key(session.Cwd), selected))
            .OrderByDescending(session => session.LastActivity)
            .ToList();
        var size = Math.Max(1, pageSize);
        var pageCount = Math.Max(1, (shown.Count + size - 1) / size);
        var current = Math.Clamp(page, 0, pageCount - 1);
        return new SearchView(tabs, shown.Skip(current * size).Take(size).ToList(), shown.Count)
            { Page = current, PageCount = pageCount };
    }

    private static SearchTab Tab(FolderTab folder, Dictionary<string, int> counts, string? selected)
    {
        return new SearchTab(folder.Key, folder.Label, counts.GetValueOrDefault(folder.Key),
            FolderComparer.Equals(folder.Key, selected));
    }

    private static bool Contains(string text, string term)
    {
        return Compare.IndexOf(text, term, Loose) >= 0;
    }

    /// <summary>A folder without a trailing separator, so "D:\site\" and "D:\site" are one tab.</summary>
    private static string Key(string folder)
    {
        return HistoryFolders.Key(folder);
    }

    /// <summary>
    ///     Every folder once, by its newest session first. A folder's label is its name, or its parent
    ///     and name when another folder has the same name.
    /// </summary>
    private static List<FolderTab> Folders(IReadOnlyList<RecentSession> sessions)
    {
        var folders = sessions
            .GroupBy(session => Key(session.Cwd), FolderComparer)
            .Select(group => (group.Key, Newest: group.Max(session => session.LastActivity)))
            .OrderByDescending(item => item.Newest)
            .ToList();
        var nameCounts = folders.GroupBy(item => ActiveSession.FolderNameOf(item.Key), FolderComparer)
            .ToDictionary(group => group.Key, group => group.Count(), FolderComparer);
        return folders
            .Select(item =>
            {
                var name = ActiveSession.FolderNameOf(item.Key);
                return new FolderTab(item.Key, nameCounts[name] > 1 ? TailOf(item.Key, name) : name);
            })
            .ToList();
    }

    /// <summary>The folder's last two segments as the path spells them ("Projects\site", "user/site").</summary>
    private static string TailOf(string folder, string name)
    {
        var parentEnd = folder.Length - name.Length - 1;
        if (parentEnd <= 0) return name;

        var parentStart = folder.LastIndexOfAny(['\\', '/'], parentEnd - 1) + 1;
        return parentStart < parentEnd ? folder[parentStart..] : name;
    }

    private sealed record FolderTab(string Key, string Label);
}