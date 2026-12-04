using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Tests.Services.Settings;

public class HistoryPinsTests
{
    private const string Site = @"D:\Projects\site";
    private const string Api = @"D:\Projects\shop-api";
    private const string Tmp = @"D:\Temp\scratch";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void Pinned_folders_keep_their_order_once_each_whatever_the_case_or_trailing_separator()
    {
        var folders = HistoryFolders.None.Pin(Site).Pin(Api).Pin(@"d:\projects\SITE\");

        Assert.Equal([Site, Api], folders.Pinned);
        Assert.True(folders.IsPinned(@"D:\Projects\shop-api\"));
        Assert.False(folders.IsPinned(Tmp));
        Assert.Equal([Api], folders.Unpin(@"D:\PROJECTS\site").Pinned);
    }

    [Fact]
    public void Hiding_a_folder_unpins_it_and_showing_it_again_brings_it_back()
    {
        var folders = HistoryFolders.None.Pin(Site).Hide(Site + "\\").Hide(Tmp);

        Assert.Empty(folders.Pinned);
        Assert.True(folders.IsHidden(Site));
        Assert.True(folders.IsHidden(Tmp));
        Assert.False(folders.Show(Site).IsHidden(Site));
        Assert.Equal([Tmp], folders.Show(Site).Hidden);
    }

    [Fact]
    public void Pinning_a_hidden_folder_shows_it()
    {
        var folders = HistoryFolders.None.Hide(Site).Pin(Site);

        Assert.False(folders.IsHidden(Site));
        Assert.True(folders.IsPinned(Site));
    }

    [Fact]
    public void Folders_compare_by_value()
    {
        Assert.Equal(HistoryFolders.None.Pin(Site).Hide(Tmp), HistoryFolders.None.Hide(Tmp).Pin(Site));
        Assert.NotEqual(HistoryFolders.None.Pin(Site).Pin(Api), HistoryFolders.None.Pin(Api).Pin(Site));
        Assert.True(HistoryFolders.None == new HistoryFolders([], []));
    }

    [Fact]
    public void A_pinned_session_goes_first_and_pinning_it_again_moves_it_up()
    {
        var pins = PinnedSessions.None.Pin(Pin("a")).Pin(Pin("b")).Pin(Pin("a"));

        Assert.Equal(["a", "b"], pins.Items.Select(pin => pin.Id));
        Assert.True(pins.Contains("b"));
        Assert.Equal(["a"], pins.Unpin("b").Items.Select(pin => pin.Id));
    }

    [Fact]
    public void Pins_past_the_limit_drop_the_oldest()
    {
        var pins = Enumerable.Range(0, PinnedSessions.MaxPins + 2)
            .Aggregate(PinnedSessions.None, (all, i) => all.Pin(Pin($"s{i}")));

        Assert.Equal(PinnedSessions.MaxPins, pins.Items.Count);
        Assert.Equal($"s{PinnedSessions.MaxPins + 1}", pins.Items[0].Id);
        Assert.False(pins.Contains("s0"));
    }

    [Fact]
    public void A_pin_remembers_what_resuming_the_session_needs()
    {
        var session = new RecentSession("abc", "Release notes", Site, Now)
            { Agent = AgentKind.Codex, AccountId = "work" };

        var back = RecentSession.From(session.ToPinnedSession());

        Assert.Equal(session.SessionId, back.SessionId);
        Assert.Equal(session.Title, back.Title);
        Assert.Equal(session.Cwd, back.Cwd);
        Assert.Equal(session.LastActivity, back.LastActivity);
        Assert.Equal(AgentKind.Codex, back.Agent);
        Assert.Equal("work", back.AccountId);
    }

    private static PinnedSession Pin(string id)
    {
        return new PinnedSession(id, AgentKind.Claude, null, "Title " + id, Site, Now);
    }
}