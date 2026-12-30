using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.History.Helpers;
using AgentsToolkit.WinUI.Components.History.Models;

namespace AgentsToolkit.WinUI.Tests.Components.History;

public class SessionSearchTests
{
    private const string All = "All";
    private const string ShopApi = @"D:\Projects\shop-api";
    private const string Site = @"D:\Projects\site";
    private const string Docs = @"D:\Projects\docs";
    private const string OldSite = @"D:\Archive\site";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static readonly RecentSession[] Sessions =
    [
        Session("a", "Fix the flaky checkout tests", ShopApi, 1, prompts: "The checkout e2e fails on CI"),
        Session("b", "Add dark mode", Site, 2, AgentKind.Codex),
        Session("c", "Write release notes", Docs, 3),
        Session("d", "Миграция базы", Site, 5, prompts: "Перенеси схему на Postgres"),
        Session("e", "Old landing page", OldSite, 30)
    ];

    private static RecentSession Session(string id, string title, string cwd, int hoursAgo,
        AgentKind agent = AgentKind.Claude, string prompts = "")
    {
        return new RecentSession(id, title, cwd, Now.AddHours(-hoursAgo)) { Agent = agent, PromptText = prompts };
    }

    private static SearchResults View(string? query, string? folder = null, int max = 50)
    {
        return SessionSearch.View(Sessions, query, folder, max, All);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void An_empty_query_lists_every_session_newest_first_with_a_tab_per_folder()
    {
        var view = View("");

        Assert.Equal(["a", "b", "c", "d", "e"], view.Results.Select(s => s.SessionId));
        Assert.Equal(5, view.Total);
        Assert.Equal([All, "shop-api", @"Projects\site", "docs", @"Archive\site"], view.Tabs.Select(t => t.Label));
        Assert.Equal([5, 1, 2, 1, 1], view.Tabs.Select(t => t.Count));
        Assert.Equal([null, ShopApi, Site, Docs, OldSite], view.Tabs.Select(t => t.Folder));
        Assert.True(view.Tabs[0].IsSelected);
        Assert.DoesNotContain(view.Tabs.Skip(1), t => t.IsSelected);
    }

    [Theory]
    [InlineData("CHECKOUT ci", "a")]
    [InlineData("codex", "b")]
    [InlineData("СХЕМУ postgres", "d")]
    [InlineData("archive", "e")]
    [InlineData("release   notes", "c")]
    public void Every_term_must_match_the_title_folder_prompts_or_agent_ignoring_case(string query, string expected)
    {
        Assert.Equal([expected], View(query).Results.Select(s => s.SessionId));
    }

    [Fact]
    public void A_query_nothing_matches_leaves_only_the_all_tab()
    {
        var view = View("kubernetes");

        Assert.Empty(view.Results);
        Assert.Equal(0, view.Total);
        Assert.Equal([All], view.Tabs.Select(t => t.Label));
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Tabs_count_matches_and_hide_folders_without_any_but_keep_the_selected_one()
    {
        var any = View("site");
        var selected = View("site", Docs);

        Assert.Equal([All, @"Projects\site", @"Archive\site"], any.Tabs.Select(t => t.Label));
        Assert.Equal([3, 2, 1], any.Tabs.Select(t => t.Count));
        Assert.Equal([All, @"Projects\site", "docs", @"Archive\site"], selected.Tabs.Select(t => t.Label));
        Assert.Equal(0, selected.Tabs[2].Count);
        Assert.True(selected.Tabs[2].IsSelected);
        Assert.Empty(selected.Results);
    }

    [Fact]
    public void A_folder_tab_lists_only_its_sessions_whatever_the_case_or_trailing_separator()
    {
        var view = View("", @"d:\projects\SITE\");

        Assert.Equal(["b", "d"], view.Results.Select(s => s.SessionId));
        Assert.Equal(2, view.Total);
        Assert.False(view.Tabs[0].IsSelected);
        Assert.True(Assert.Single(view.Tabs, t => t.IsSelected).Folder == Site);
    }

    [Fact]
    public void Results_are_capped_but_the_total_counts_every_match()
    {
        var view = View("", max: 2);

        Assert.Equal(["a", "b"], view.Results.Select(s => s.SessionId));
        Assert.Equal(5, view.Total);
    }

    [Fact]
    public void Results_turn_pages_and_a_page_past_the_end_shows_the_last()
    {
        var second = SessionSearch.View(Sessions, "", null, 2, All, 1);
        var past = SessionSearch.View(Sessions, "", null, 2, All, 9);

        Assert.Equal(["c", "d"], second.Results.Select(s => s.SessionId));
        Assert.Equal(1, second.Page);
        Assert.Equal(3, second.PageCount);
        Assert.Equal(["e"], past.Results.Select(s => s.SessionId));
        Assert.Equal(2, past.Page);
        Assert.Equal(1, View("kubernetes").PageCount);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void A_hidden_folder_leaves_the_history_with_its_sessions()
    {
        var view = SessionSearch.View(Sessions, "", null, 50, All, folders: HistoryFolders.None.Hide(Site));

        Assert.Equal(["a", "c", "e"], view.Results.Select(s => s.SessionId));
        Assert.Equal([All, "shop-api", "docs", "site"], view.Tabs.Select(t => t.Label));
        Assert.Equal(3, view.Tabs[0].Count);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Pinned_tabs_come_right_after_all_in_pin_order_and_stay_without_matches()
    {
        var folders = HistoryFolders.None.Pin(Docs).Pin(OldSite).Pin(@"D:\Projects\gone");

        var view = SessionSearch.View(Sessions, "checkout", null, 50, All, folders: folders);

        Assert.Equal([All, "docs", @"Archive\site", "shop-api"], view.Tabs.Select(t => t.Label));
        Assert.Equal([false, true, true, false], view.Tabs.Select(t => t.IsPinned));
        Assert.Equal([1, 0, 0, 1], view.Tabs.Select(t => t.Count));
    }

    [Fact]
    public void Terms_split_on_whitespace()
    {
        Assert.Equal(["dark", "mode"], SessionSearch.Terms("  dark \t mode "));
        Assert.Empty(SessionSearch.Terms(null));
    }

    [Fact]
    public void Folder_names_on_unix_keep_their_separator()
    {
        RecentSession[] sessions =
        [
            Session("x", "One", "/home/user/a/site", 1),
            Session("y", "Two", "/home/user/b/site/", 2),
            Session("z", "Three", "/home/user/tools", 3)
        ];

        var view = SessionSearch.View(sessions, "", null, 50, All);

        Assert.Equal([All, "a/site", "b/site", "tools"], view.Tabs.Select(t => t.Label));
    }
}