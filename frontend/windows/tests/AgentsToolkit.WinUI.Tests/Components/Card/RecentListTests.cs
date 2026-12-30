using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Card.Helpers;
using AgentsToolkit.WinUI.Components.History.Helpers;

namespace AgentsToolkit.WinUI.Tests.Components.Card;

public class RecentListTests
{
    private const string Site = @"D:\Projects\site";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static RecentSession Session(string id, int hoursAgo, string title = "")
    {
        return new RecentSession(id, title.Length > 0 ? title : "Session " + id, Site, Now.AddHours(-hoursAgo));
    }

    private static PinnedSessions Pins(params RecentSession[] sessions)
    {
        return sessions.Reverse()
            .Aggregate(PinnedSessions.None, (pins, session) => pins.Pin(session.ToPinnedSession()));
    }

    [Fact]
    public void Pinned_sessions_come_first_in_pin_order_and_take_the_places_of_the_others()
    {
        var recent = new[] { Session("a", 1), Session("b", 2), Session("c", 3), Session("d", 4), Session("e", 5) };
        var pins = Pins(Session("old", 300), Session("c", 3));

        var list = RecentList.Compose(recent, pins, new HashSet<string>(), 5);

        Assert.Equal(["old", "c", "a", "b", "d"], list.Select(item => item.Session.SessionId));
        Assert.Equal([true, true, false, false, false], list.Select(item => item.IsPinned));
    }

    [Fact]
    public void A_server_s_pin_stands_for_that_server_s_session_only()
    {
        var local = Session("a", 1);
        var remote = Session("a", 2) with { MachineId = "build" };
        var pins = Pins(remote);

        var list = RecentList.Compose([local, remote], pins, new HashSet<string>(), 5);

        Assert.Equal([("build", true), (null, false)], list.Select(item => (item.Session.MachineId, item.IsPinned)));
    }

    [Fact]
    public void A_pinned_session_shows_its_fresh_title_when_it_is_among_the_recent_ones()
    {
        var pins = Pins(Session("a", 9, "Old title"));

        var list = RecentList.Compose([Session("a", 1, "New title")], pins, new HashSet<string>(), 5);

        Assert.Equal("New title", Assert.Single(list).Session.Title);
    }

    [Fact]
    public void A_running_pinned_session_is_left_out_while_it_runs()
    {
        var pins = Pins(Session("live", 1), Session("x", 2));

        var list = RecentList.Compose([Session("y", 3)], pins, new HashSet<string> { "live" }, 5);

        Assert.Equal(["x", "y"], list.Select(item => item.Session.SessionId));
    }

    [Fact]
    public void More_pins_than_places_are_all_shown()
    {
        var pins = Pins(Session("p1", 10), Session("p2", 11), Session("p3", 12));

        var list = RecentList.Compose([Session("a", 1)], pins, new HashSet<string>(), 2);

        Assert.Equal(["p1", "p2", "p3"], list.Select(item => item.Session.SessionId));
    }

    [Fact]
    public void Without_pins_the_newest_sessions_are_kept_in_order()
    {
        var list = RecentList.Compose([Session("a", 1), Session("b", 2), Session("c", 3)], PinnedSessions.None,
            new HashSet<string>(), 2);

        Assert.Equal(["a", "b"], list.Select(item => item.Session.SessionId));
        Assert.DoesNotContain(list, item => item.IsPinned);
    }

    [Theory]
    [InlineData(0, 1, new[] { 0 })]
    [InlineData(2, 5, new[] { 0, 1, 2, 3, 4 })]
    [InlineData(0, 12, new[] { 0, 1, -1, 11 })]
    [InlineData(5, 12, new[] { 0, -1, 4, 5, 6, -1, 11 })]
    [InlineData(2, 12, new[] { 0, 1, 2, 3, -1, 11 })]
    [InlineData(11, 12, new[] { 0, -1, 10, 11 })]
    [InlineData(3, 7, new[] { 0, 1, 2, 3, 4, 5, 6 })]
    public void The_pager_shows_the_ends_the_current_page_and_its_neighbours_with_gaps(int current, int count,
        int[] expected)
    {
        Assert.Equal(expected.Select(page => page < 0 ? (int?)null : page), Pager.Pages(current, count));
    }
}