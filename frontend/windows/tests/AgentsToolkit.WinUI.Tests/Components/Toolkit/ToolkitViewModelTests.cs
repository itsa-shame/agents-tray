using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Toolkit.Helpers;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Toolkit;

public class ToolkitViewModelTests
{
    private const string Build = "build-box";

    private static readonly Texts En = Texts.For(Language.En);

    private static readonly ToolkitInfo On = new()
    {
        Enabled = true,
        Counts = [new ToolkitCount(ToolkitKind.Skills, 4), new ToolkitCount(ToolkitKind.Servers, 2)],
        LastPass = new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.Zero),
        Folders =
        [
            new ToolkitFolderInfo("local/main", null, "main"),
            new ToolkitFolderInfo("local/work", null, "work") { Failed = 2 },
            new ToolkitFolderInfo($"{Build}/main", Build, "main") { Unread = "not connected" }
        ]
    };

    private readonly FakeToolkitActions _actions = new();

    /// <summary>The sheets the page opened, in order.</summary>
    private readonly List<SheetViewModel> _sheets = [];

    private ToolkitViewModel Page()
    {
        return new ToolkitViewModel(_actions, En, _sheets.Add, folder => $"[{folder}]");
    }

    private static AccountRow Account(string id, string? machineId = null, bool connected = true)
    {
        return new AccountRow(id, id, "", false, true, ValueList<LimitRow>.Empty, null, "")
        {
            MachineId = machineId, SharedToolkit = connected
        };
    }

    [Fact]
    public void Off_shows_the_switch_alone_and_on_shows_what_the_toolkit_holds()
    {
        var page = Page();
        Assert.False(page.HasInfo);
        Assert.False(page.CanToggle);

        page.Show(new ToolkitInfo());
        Assert.True(page.CanToggle);
        Assert.False(page.IsEnabled);
        Assert.Equal(En.ToolkitNever, page.LastPassText);

        page.Show(On);
        Assert.True(page.IsEnabled);
        Assert.Equal(Texts.Fill(En.ToolkitCounts, 4, 0, 0, 2), page.CountsText);
        Assert.Equal(ToolkitWords.When(On.LastPass!.Value), page.LastPassText);
        Assert.False(page.HasConflicts);

        page.Show(On with { Busy = true });
        Assert.Equal(En.ToolkitBusy, page.LastPassText);
    }

    [Fact]
    public void Every_subscription_has_its_box_with_what_the_last_pass_found_of_its_folder()
    {
        var page = Page();
        page.Show(On);
        page.ShowSubscriptions([Account("main"), Account("work"), Account("main", Build), Account("spare", null, false)]);

        Assert.Equal(
            [
                "toolkit-subscription:local/main", "toolkit-subscription:local/work",
                $"toolkit-subscription:{Build}/main", "toolkit-subscription:local/spare"
            ],
            page.Subscriptions.Select(row => row.Id));
        Assert.Equal(["[local/main]", "[local/work]", $"[{Build}/main]", "[local/spare]"],
            page.Subscriptions.Select(row => row.Text));
        Assert.Equal([true, true, true, false], page.Subscriptions.Select(row => row.IsChecked));
        Assert.Null(page.Subscriptions[0].Note);
        Assert.Equal(Texts.Fill(En.ToolkitFailed, 2), page.Subscriptions[1].Note);
        Assert.Equal(Texts.Fill(En.ToolkitUnread, "not connected"), page.Subscriptions[2].Note);

        // A server that follows another computer's toolkit says so on each of its subscriptions.
        page.Show(On with { Foreign = [Build] });
        Assert.Equal(En.ToolkitForeign, page.Subscriptions[2].Note);
        Assert.Null(page.Subscriptions[0].Note);
    }

    [Fact]
    public void Turning_it_on_opens_the_first_merge_and_turning_it_off_saves_at_once()
    {
        var page = Page();
        page.Show(new ToolkitInfo());
        _actions.Previews.Enqueue(new ToolkitPreviewInfo());

        page.ToggleCommand.Execute(null);

        var sheet = Assert.IsType<ToolkitMergeSheetViewModel>(Assert.Single(_sheets));
        Assert.Equal(En.ToolkitEnableTitle, sheet.Title);
        // The sheet reads the merge's conflicts at once: the first merge, no choices yet.
        Assert.Equal([(null, null, null)], _actions.Previewed);
        Assert.Equal(0, _actions.Disables);

        page.Show(On);
        page.ToggleCommand.Execute(null);

        Assert.Equal(1, _actions.Disables);
        Assert.Single(_sheets);
        Assert.False(page.IsEnabled);
    }

    [Fact]
    public void A_box_ticked_while_the_toolkit_is_on_opens_that_subscription_s_merge()
    {
        var page = Page();
        page.Show(On);
        page.ShowSubscriptions([Account("main", Build, false)]);
        _actions.Previews.Enqueue(new ToolkitPreviewInfo());

        page.Subscriptions[0].ToggleCommand.Execute(null);

        var sheet = Assert.IsType<ToolkitMergeSheetViewModel>(Assert.Single(_sheets));
        Assert.Equal(Texts.Fill(En.ToolkitJoinTitle, $"[{Build}/main]"), sheet.Title);
        Assert.Equal([(Build, "main", null)], _actions.Previewed);
        Assert.Empty(_actions.Sets);
    }

    [Fact]
    public void Other_boxes_save_at_once_and_a_refusal_shows_under_the_switch()
    {
        var page = Page();
        page.Show(On);
        page.ShowSubscriptions([Account("main")]);

        page.Subscriptions[0].ToggleCommand.Execute(null);
        Assert.Equal([(null, "main", false, null)], _actions.Sets);

        // While the toolkit is off a tick only stores the flag: the first merge takes the folder in.
        page.Show(new ToolkitInfo());
        page.ShowSubscriptions([Account("work", null, false)]);
        _actions.SetError = "the subscription is gone";
        page.Subscriptions[0].ToggleCommand.Execute(null);

        Assert.Equal((null, "work", true, null), _actions.Sets[1]);
        Assert.Empty(_sheets);
        Assert.Equal("the subscription is gone", page.Error);
    }

    [Fact]
    public void Open_conflicts_are_listed_and_resolve_opens_them_in_the_sheet_without_reading_again()
    {
        var page = Page();
        var conflict = new ToolkitConflictInfo("skills/review",
            [new ToolkitVariantInfo("a", ["local/main"]), new ToolkitVariantInfo("b", ["local/work"])])
        {
            Kind = ToolkitKind.Skills, Name = "review"
        };
        page.Show(On with { Conflicts = [conflict] });

        Assert.True(page.HasConflicts);
        Assert.Equal($"{En.ToolkitKindSkill} review", page.ConflictsText);

        page.ResolveCommand.Execute(null);

        var sheet = Assert.IsType<ToolkitMergeSheetViewModel>(Assert.Single(_sheets));
        Assert.Equal(["skills/review"], sheet.Conflicts.Select(row => row.Id));
        Assert.Empty(_actions.Previewed);
    }

    [Fact]
    public void A_refused_read_shows_the_backend_s_words()
    {
        var page = Page();
        _actions.Info = null;

        page.Refresh();

        Assert.Equal($"{En.ActionError}: the toolkit cannot be read", page.Error);
        Assert.False(page.HasInfo);
    }
}
