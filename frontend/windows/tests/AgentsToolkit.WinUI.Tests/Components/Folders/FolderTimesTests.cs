using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Components.Folders.Helpers;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Folders;

public class FolderTimesTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly Texts Ru = Texts.For(Language.Ru);

    private static readonly FolderState Plain = new("build-box", @"D:\Projects\site",
        "/home/agents-toolkit/projects/site-1", FolderActivity.InStep);

    [Fact]
    public void The_files_say_when_they_were_synchronized_and_from_which_side()
    {
        var fromServer = Plain with { SyncedAt = Now.AddMinutes(-4), SyncedFrom = FolderSource.Server };
        var both = Plain with { SyncedAt = Now.AddSeconds(-20), SyncedFrom = FolderSource.Both };

        Assert.Equal("11:56 (4m ago), changes came from the server", FolderTimes.Files(fromServer, En, Now, Utc));
        Assert.Equal("11:56 (4 мин назад), изменения пришли с сервера", FolderTimes.Files(fromServer, Ru, Now, Utc));
        Assert.Equal("11:59 (<1m ago), changes came from both sides", FolderTimes.Files(both, En, Now, Utc));
        Assert.Equal("nothing has been synchronized yet", FolderTimes.Files(Plain, En, Now, Utc));
        Assert.Equal("11:56, from the server", FolderTimes.SyncedShort(fromServer, En, Now, Utc));
        Assert.Equal("—", FolderTimes.SyncedShort(Plain, En, Now, Utc));
    }

    [Fact]
    public void Another_day_shows_with_its_date_and_the_zone_moves_the_clock()
    {
        var yesterday = Plain with { SyncedAt = Now.AddHours(-26), SyncedFrom = FolderSource.Local };
        var east = TimeZoneInfo.CreateCustomTimeZone("east", TimeSpan.FromHours(3), "east", "east");

        Assert.Equal("2026-11-16 10:00 (1d 2h ago), changes came from this computer",
            FolderTimes.Files(yesterday, En, Now, Utc));
        Assert.Equal("2026-11-16 13:00, from this computer", FolderTimes.SyncedShort(yesterday, En, Now, east));
        Assert.Equal("14:56", FolderTimes.Clock(Now.AddMinutes(-4), Now, east));
    }

    [Fact]
    public void The_history_says_what_moved_last_when_it_was_checked_and_that_a_plain_folder_has_none()
    {
        var repository = Plain with { Repository = true };
        var moved = repository with
        {
            HistoryMovedAt = Now.AddMinutes(-37), HistoryMovedFrom = FolderSource.Local, ExchangedAt = Now.AddMinutes(-2)
        };

        Assert.Equal("11:23 (37m ago), branches and tags came from this computer; checked 2m ago",
            FolderTimes.History(moved, En, Now, Utc));
        Assert.Equal("11:23 (37 мин назад), ветки и теги пришли с этого компьютера; проверено 2 мин назад",
            FolderTimes.History(moved, Ru, Now, Utc));
        Assert.Equal("no branch or tag has moved yet; checked 2m ago",
            FolderTimes.History(repository with { ExchangedAt = Now.AddMinutes(-2) }, En, Now, Utc));
        Assert.Equal("no branch or tag has moved yet", FolderTimes.History(repository, En, Now, Utc));
        Assert.Equal("not a git repository: only the files are kept in step", FolderTimes.History(Plain, En, Now, Utc));
    }

    [Fact]
    public void The_details_show_the_copy_and_the_line_endings_only_when_the_review_changed_them()
    {
        var details = new FolderDetailsViewModel(new FakeFolderActions(), En, _ => { });

        details.Show(Plain with { LineEndings = LineEndingChoice.Lf }, En, Now, Utc);
        Assert.Equal("/home/agents-toolkit/projects/site-1", details.ServerFolder);
        Assert.True(details.HasLineEndings);
        Assert.Equal("switched to LF", details.LineEndingsText);

        details.Show(Plain, En, Now, Utc);
        Assert.False(details.HasLineEndings);

        details.Show(null, En, Now, Utc);
        Assert.Equal("", details.FilesText);
        Assert.Equal("", details.ServerFolder);
    }
}
