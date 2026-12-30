using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Toolkit.Helpers;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Toolkit;

/// <summary>The toolkit's history on the Toolkit page and in its sheets (docs/toolkit-history/PLAN.md, H4).</summary>
public class ToolkitHistoryTests
{
    private const string Newest = "20261218-101500-000-000";
    private const string Older = "20261217-090000-000-000";

    private static readonly Texts En = Texts.For(Language.En);

    private static readonly ToolkitHistoryRecordInfo Edit = new(Newest, new DateTimeOffset(2026, 12, 18, 10, 15, 0,
        TimeSpan.Zero), ToolkitHistoryCause.Pass,
    [
        new ToolkitHistoryEntryInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Changed) { Origins = ["local/main"] },
        new ToolkitHistoryEntryInfo(ToolkitKind.Rules, "style", ToolkitHistoryChange.Added) { Origins = ["local/gone"] }
    ])
    {
        Folders = [new ToolkitHistoryFolder("local/gone", "Old work")]
    };

    private static readonly ToolkitHistoryRecordInfo Merge = new(Older, new DateTimeOffset(2026, 12, 17, 9, 0, 0,
        TimeSpan.Zero), ToolkitHistoryCause.Merge, [new ToolkitHistoryEntryInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Added)]);

    private static readonly ToolkitChangeInfo EditChange = new(Edit,
    [
        new ToolkitEntryChangeInfo(ToolkitKind.Skills, "review", ToolkitHistoryChange.Changed)
        {
            Texts =
            [
                new ToolkitTextDiff(ToolkitTextKind.File, "SKILL.md", ToolkitHistoryChange.Changed)
                {
                    Hunks =
                    [
                        new ToolkitDiffHunk(1, 1, [
                            new ToolkitDiffLine(ToolkitDiffLineKind.Context, "Read the diff."),
                            new ToolkitDiffLine(ToolkitDiffLineKind.Removed, "Once."),
                            new ToolkitDiffLine(ToolkitDiffLineKind.Added, "Twice.")
                        ]),
                        new ToolkitDiffHunk(20, 20, [new ToolkitDiffLine(ToolkitDiffLineKind.Added, "The end.")])
                    ]
                },
                new ToolkitTextDiff(ToolkitTextKind.File, "tool.bin", ToolkitHistoryChange.Added) { Binary = true, NewSize = 5 }
            ],
            CanRestore = true,
            InUndo = true
        },
        new ToolkitEntryChangeInfo(ToolkitKind.Rules, "style", ToolkitHistoryChange.Added) { CanRestore = true }
    ]) { CanUndo = true };

    private readonly FakeToolkitActions _actions = new();

    private readonly List<SheetViewModel> _sheets = [];

    [Fact]
    public void The_page_reads_the_newest_changes_once_per_newest_change()
    {
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Edit, Merge]));
        var page = Page();

        page.Show(new ToolkitInfo { Enabled = true, LastChange = Newest });
        page.Show(new ToolkitInfo { Enabled = true, LastChange = Newest, Busy = true });
        page.Show(new ToolkitInfo { Enabled = true, LastChange = "20261218-110000-000-000" });

        Assert.Equal(2, _actions.HistoryAsked.Count);
        Assert.All(_actions.HistoryAsked, asked =>
        {
            Assert.Null(asked.Before);
            Assert.Equal(ToolkitViewModel.HistoryShown, asked.Limit);
            Assert.Null(asked.Key);
        });
        Assert.True(page.ShowHistoryEmpty);
        Assert.False(page.HasHistory);
    }

    [Fact]
    public void A_page_row_words_its_change_and_opens_it_in_the_sheet()
    {
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Edit, Merge]));
        var page = Page();
        page.Show(new ToolkitInfo { Enabled = true, LastChange = Newest });

        var row = page.HistoryRows[0];
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Edit, Merge]));
        _actions.Changes[Older] = new ToolkitChangeInfo(Merge, []);
        page.HistoryRows[1].SelectCommand.Execute(null);

        Assert.Equal($"{En.ToolkitCausePass} · {Texts.Fill(En.ToolkitHistoryFrom, "[local/main], Old work")}", row.Title);
        Assert.Equal($"skill review — {En.ToolkitHistoryChanged} · rule style — {En.ToolkitHistoryAdded}", row.Entries);
        Assert.Equal($"toolkit-history-row:{Newest}", row.AutomationId);
        var sheet = Assert.IsType<ToolkitHistorySheetViewModel>(Assert.Single(_sheets));
        Assert.Equal($"toolkit-change:{Older}", sheet.Records[1].AutomationId);
        Assert.True(sheet.Records[1].IsSelected);
        Assert.Empty(sheet.Entries);
    }

    [Fact]
    public void The_sheet_opens_the_newest_change_with_its_first_entry_s_diff_and_what_an_undo_does()
    {
        var sheet = Sheet();

        sheet.Start();

        var asked = _actions.HistoryAsked.Single();
        Assert.Null(asked.Before);
        Assert.Equal(ToolkitHistorySheetViewModel.PageSize, asked.Limit);
        Assert.Null(asked.Key);
        Assert.True(sheet.Records[0].IsSelected);
        Assert.Equal(["skills/review", "rules/style"], sheet.Entries.Select(entry => entry.Key));
        Assert.True(sheet.Entries[0].IsSelected);
        Assert.Equal(
        [
            $"SKILL.md — {En.ToolkitHistoryChanged}", "  Read the diff.", "− Once.", "+ Twice.", "⋯", "+ The end.",
            $"tool.bin — {En.ToolkitHistoryAdded}", Texts.Fill(En.ToolkitDiffBinary, "—", "5")
        ], sheet.Lines.Select(line => line.Text));
        Assert.True(sheet.Lines[3].IsAdded);
        Assert.True(sheet.Lines[2].IsRemoved);
        Assert.True(sheet.Lines[0].IsHeader);
        Assert.Equal(Texts.Fill(En.ToolkitHistoryUndoTakes, "skill review") + Environment.NewLine +
                     Texts.Fill(En.ToolkitHistoryUndoLeaves, "rule style"), sheet.UndoText);
        Assert.True(sheet.CanPrimary);
        Assert.Equal(En.ToolkitHistoryUndo, sheet.PrimaryText);
        Assert.True(sheet.CanRestore);
        Assert.False(sheet.HasMore);
    }

    [Fact]
    public void A_change_chosen_while_the_newest_one_loads_stays_open()
    {
        var sheet = Sheet();
        var newest = new TaskCompletionSource<ToolkitChangeInfo>();
        _actions.HeldChanges[Newest] = newest;
        sheet.Start();

        sheet.Records[1].SelectCommand.Execute(null);
        newest.SetResult(EditChange);

        Assert.True(sheet.Records[1].IsSelected);
        Assert.False(sheet.Records[0].IsSelected);
        Assert.Empty(sheet.Entries);
    }

    [Fact]
    public void Restore_puts_the_chosen_entry_back_and_the_same_change_stays_open()
    {
        var sheet = Sheet();
        sheet.Start();
        sheet.Entries[1].SelectCommand.Execute(null);
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Edit, Merge]));

        sheet.RestoreCommand.Execute(null);

        Assert.Equal((Newest, "rules/style"), _actions.Restored.Single());
        Assert.Equal(En.ToolkitHistoryRestored, sheet.Note);
        Assert.Equal(2, _actions.HistoryAsked.Count);
        Assert.True(sheet.Records[0].IsSelected);
        Assert.Empty(sheet.Lines);
    }

    [Fact]
    public void Undo_says_what_it_left_as_it_is()
    {
        _actions.UndoLeft = ["rules/style"];
        var sheet = Sheet();
        sheet.Start();

        sheet.PrimaryCommand.Execute(null);

        Assert.Equal([Newest], _actions.Undone);
        Assert.Equal(Texts.Fill(En.ToolkitHistoryUndoneLeft, "rule style"), sheet.Note);
    }

    [Fact]
    public void Only_this_entry_narrows_the_list_and_All_entries_widens_it_again()
    {
        var sheet = Sheet();
        sheet.Start();
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Edit, Merge]));
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Edit, Merge]));

        sheet.NarrowCommand.Execute(null);
        var narrowed = (sheet.HasFilter, sheet.FilterText, sheet.CanNarrow);
        sheet.WidenCommand.Execute(null);

        Assert.Equal("skills/review", _actions.HistoryAsked[1].Key);
        Assert.Equal((true, Texts.Fill(En.ToolkitHistoryFilter, "skill review"), false), narrowed);
        Assert.Null(_actions.HistoryAsked[2].Key);
        Assert.False(sheet.HasFilter);
    }

    [Fact]
    public void Older_changes_come_after_the_shown_ones_and_a_refusal_shows_under_the_sheet()
    {
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Edit]) { Next = Newest });
        _actions.Changes[Newest] = EditChange;
        var sheet = new ToolkitHistorySheetViewModel(_actions, En, folder => $"[{folder}]");
        sheet.Start();
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Merge]));
        _actions.Pages.Enqueue(null);

        sheet.MoreCommand.Execute(null);
        var afterMore = sheet.Records.Select(row => row.Id).ToList();
        sheet.MoreCommand.Execute(null);
        var askedAtTheEnd = _actions.HistoryAsked.Count;
        sheet.Start();

        Assert.Equal([Newest, Older], afterMore);
        Assert.Equal(Newest, _actions.HistoryAsked[1].Before);
        Assert.False(sheet.HasMore);
        Assert.Equal(2, askedAtTheEnd);
        Assert.NotNull(sheet.Error);
    }

    [Fact]
    public void Clear_history_asks_in_a_sheet_then_the_page_shows_the_new_start()
    {
        var page = Page();
        page.Show(new ToolkitInfo { Enabled = true });

        page.ClearHistoryCommand.Execute(null);
        var clear = Assert.IsType<ToolkitClearSheetViewModel>(Assert.Single(_sheets));
        var closed = false;
        clear.Closed += (_, _) => closed = true;
        clear.PrimaryCommand.Execute(null);

        Assert.Equal(1, _actions.Clears);
        Assert.True(closed);
        Assert.Equal("toolkit-clear-history", clear.PrimaryId);
        Assert.Equal(2, _actions.HistoryAsked.Count);
    }

    [Theory]
    [InlineData(ToolkitTextKind.Native, "claude-rule", "Claude")]
    [InlineData(ToolkitTextKind.HiddenNative, "codex-server", "Codex")]
    [InlineData(ToolkitTextKind.Native, "agy-agent", "Antigravity")]
    public void An_agent_s_own_text_is_named_after_its_agent(ToolkitTextKind kind, string format, string agent)
    {
        var part = ToolkitHistoryWords.Part(En, new ToolkitTextDiff(kind, format, ToolkitHistoryChange.Changed));

        Assert.Contains(agent, part, StringComparison.Ordinal);
    }

    private ToolkitViewModel Page()
    {
        return new ToolkitViewModel(_actions, En, _sheets.Add, folder => folder == "local/main" ? "[local/main]" : folder);
    }

    private ToolkitHistorySheetViewModel Sheet()
    {
        _actions.Pages.Enqueue(new ToolkitHistoryPageInfo([Edit, Merge]));
        _actions.Changes[Newest] = EditChange;
        _actions.Changes[Older] = new ToolkitChangeInfo(Merge, []);
        return new ToolkitHistorySheetViewModel(_actions, En, folder => folder == "local/main" ? "[local/main]" : folder);
    }
}
