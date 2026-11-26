using System.Globalization;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Sessions;

namespace AgentsTray.Core.Presentation;

/// <summary>A tab of the session search: every folder (<see cref="Folder"/> null) or one project folder.</summary>
/// <param name="Count">Sessions in the tab that match the query.</param>
public sealed record SearchTab(string? Folder, string Label, int Count, bool IsSelected);

/// <summary>What the session search shows for a query and a tab.</summary>
/// <param name="Results">The newest matches of the selected tab, at most the requested number.</param>
/// <param name="Total">Every match of the selected tab.</param>
public sealed record SearchView(IReadOnlyList<SearchTab> Tabs, IReadOnlyList<RecentSession> Results, int Total);

/// <summary>
/// Searches finished sessions: every term of the query must appear (case and accents ignored) in
/// the title, the folder, the prompts or the agent's name. Tabs are the project folders, newest
/// first; a tab without matches is hidden unless it is the selected one.
/// </summary>
public static class SessionSearch
{
    private const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
    private static readonly CompareInfo Compare = CultureInfo.InvariantCulture.CompareInfo;
    private static readonly StringComparer FolderComparer = StringComparer.OrdinalIgnoreCase;

    public static IReadOnlyList<string> Terms(string? query) =>
        string.IsNullOrWhiteSpace(query) ? [] : query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    public static bool Matches(RecentSession session, IReadOnlyList<string> terms) =>
        terms.All(term => Contains(session.Title, term) || Contains(session.Cwd, term) || Contains(session.PromptText, term)
            || Contains(AgentKinds.DisplayName(session.Agent), term));

    /// <param name="folder">The selected tab's folder; null selects every folder.</param>
    /// <param name="allLabel">The label of the tab with every folder.</param>
    public static SearchView View(IReadOnlyList<RecentSession> sessions, string? query, string? folder, int maxResults, string allLabel)
    {
        var selected = folder is null ? null : Key(folder);
        var terms = Terms(query);
        var matches = sessions.Where(session => Matches(session, terms)).ToList();
        var folders = Folders(sessions);
        var counts = matches.GroupBy(session => Key(session.Cwd), FolderComparer).ToDictionary(g => g.Key, g => g.Count(), FolderComparer);
        var tabs = new List<SearchTab> { new(null, allLabel, matches.Count, selected is null) };
        tabs.AddRange(folders
            .Where(f => counts.ContainsKey(f.Key) || FolderComparer.Equals(f.Key, selected))
            .Select(f => new SearchTab(f.Key, f.Label, counts.GetValueOrDefault(f.Key), FolderComparer.Equals(f.Key, selected))));
        var shown = matches
            .Where(session => selected is null || FolderComparer.Equals(Key(session.Cwd), selected))
            .OrderByDescending(session => session.LastActivity)
            .ToList();
        return new SearchView(tabs, shown.Take(maxResults).ToList(), shown.Count);
    }

    private static bool Contains(string text, string term) => Compare.IndexOf(text, term, Loose) >= 0;

    /// <summary>A folder without a trailing separator, so "D:\site\" and "D:\site" are one tab.</summary>
    private static string Key(string folder)
    {
        var trimmed = folder.TrimEnd('\\', '/');
        return trimmed.Length > 0 ? trimmed : folder;
    }

    /// <summary>
    /// Every folder once, by its newest session first. A folder's label is its name, or its parent
    /// and name when another folder has the same name.
    /// </summary>
    private static List<FolderTab> Folders(IReadOnlyList<RecentSession> sessions)
    {
        var folders = sessions
            .GroupBy(session => Key(session.Cwd), FolderComparer)
            .Select(group => (Key: group.Key, Newest: group.Max(session => session.LastActivity)))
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
        if (parentEnd <= 0)
        {
            return name;
        }

        var parentStart = folder.LastIndexOfAny(['\\', '/'], parentEnd - 1) + 1;
        return parentStart < parentEnd ? folder[parentStart..] : name;
    }

    private sealed record FolderTab(string Key, string Label);
}
