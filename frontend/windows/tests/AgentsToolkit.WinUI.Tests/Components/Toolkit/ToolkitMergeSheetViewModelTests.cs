using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Toolkit;

public class ToolkitMergeSheetViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly ToolkitConflictInfo Review = new("skills/review",
    [
        new ToolkitVariantInfo("a", ["local/main"]) { Text = "Review the diff." },
        new ToolkitVariantInfo("b", ["local/work", "build-box/main"]) { Text = "Review every file." },
        new ToolkitVariantInfo("gone", ["local/spare"]) { Kind = ToolkitVariantKind.Removed }
    ])
    {
        Kind = ToolkitKind.Skills, Name = "review"
    };

    private static readonly ToolkitConflictInfo Lost = new("removed:local/work",
    [
        new ToolkitVariantInfo("remove", ["local/work"]) { Kind = ToolkitVariantKind.Removed },
        new ToolkitVariantInfo("restore", []) { Kind = ToolkitVariantKind.Restore }
    ])
    {
        RemovedIn = "local/work", Keys = ["skills/a", "skills/b", "rules/c"]
    };

    private static readonly ToolkitPreviewInfo Changes = new()
    {
        Changes =
        [
            new ToolkitFolderChanges("local/work",
            [
                new ToolkitChange(ToolkitKind.Skills, "review", ToolkitChangeKind.Replaced),
                new ToolkitChange(ToolkitKind.Servers, "files", ToolkitChangeKind.Added)
                {
                    NotHere = NotHereReason.OtherOs
                },
                new ToolkitChange(ToolkitKind.Agents, "planner", ToolkitChangeKind.Added)
                {
                    Notes = [new ToolkitNote(ToolkitNoteKind.ShellInjection)]
                }
            ])
        ]
    };

    private readonly FakeToolkitActions _actions = new();

    private ToolkitMergeSheetViewModel Sheet(ToolkitSheetMode mode, string? machineId = null, string? accountId = null)
    {
        return new ToolkitMergeSheetViewModel(_actions, En, mode, folder => $"[{folder}]")
        {
            MachineId = machineId, AccountId = accountId, JoiningName = "[local/work]"
        };
    }

    [Fact]
    public void The_first_merge_reads_its_conflicts_waits_for_a_choice_each_shows_the_changes_then_turns_it_on()
    {
        _actions.Previews.Enqueue(new ToolkitPreviewInfo { Conflicts = [Review] });
        _actions.Previews.Enqueue(Changes);
        var sheet = Sheet(ToolkitSheetMode.Enable);
        var closed = false;
        sheet.Closed += (_, _) => closed = true;

        sheet.Start();

        Assert.True(sheet.IsConflictsStep);
        Assert.Equal(["Conflicts", "Changes"], sheet.Steps.Select(step => step.Key));
        var review = Assert.Single(sheet.Conflicts);
        Assert.Equal($"{En.ToolkitKindSkill} review", review.Title);
        Assert.Equal(
            [
                Texts.Fill(En.ToolkitVariantFrom, "[local/main]"),
                Texts.Fill(En.ToolkitVariantFrom, "[local/work], [build-box/main]"),
                En.ToolkitVariantRemoved
            ],
            review.Variants.Select(variant => variant.Label));
        Assert.Equal("toolkit-variant:skills/review:b", review.Variants[1].Id);
        Assert.False(sheet.CanPrimary);
        Assert.Equal(En.Next, sheet.PrimaryText);

        review.Variants[1].ChooseCommand.Execute(null);

        Assert.Equal("Review every file.", review.ChosenText);
        Assert.Equal([false, true, false], review.Variants.Select(variant => variant.IsChecked));
        Assert.True(sheet.CanPrimary);

        sheet.PrimaryCommand.Execute(null);

        Assert.Equal(new Dictionary<string, string> { ["skills/review"] = "b" }, _actions.Previewed[1].Choices);
        Assert.True(sheet.IsChangesStep);
        Assert.Equal(En.ToolkitEnableButton, sheet.PrimaryText);
        Assert.Equal(
            [
                "[local/work]",
                $"    {En.ToolkitChangeReplaced} · {En.ToolkitKindSkill} review",
                $"    {En.ToolkitChangeAdded} · {En.ToolkitKindServer} files — {En.ToolkitNotHereOtherOs}",
                $"    {En.ToolkitChangeAdded} · {En.ToolkitKindAgent} planner",
                "        " + En.ToolkitNoteShellInjection
            ],
            sheet.ChangesText.Split(Environment.NewLine));

        sheet.PrimaryCommand.Execute(null);

        Assert.Equal(new Dictionary<string, string> { ["skills/review"] = "b" }, Assert.Single(_actions.Enabled));
        Assert.True(closed);
    }

    [Fact]
    public void Nothing_differing_goes_straight_on_and_nothing_to_change_says_so()
    {
        _actions.Previews.Enqueue(new ToolkitPreviewInfo());
        _actions.Previews.Enqueue(new ToolkitPreviewInfo());
        var sheet = Sheet(ToolkitSheetMode.Enable);

        sheet.Start();

        Assert.True(sheet.ShowNoConflicts);
        Assert.True(sheet.CanPrimary);

        sheet.PrimaryCommand.Execute(null);

        Assert.True(sheet.ShowNoChanges);
        Assert.True(sheet.CanGoBack);
        sheet.BackCommand.Execute(null);
        Assert.True(sheet.IsConflictsStep);
    }

    [Fact]
    public void Folders_that_changed_meanwhile_bring_the_sheet_back_to_the_conflicts_open_now()
    {
        _actions.Previews.Enqueue(new ToolkitPreviewInfo());
        _actions.Previews.Enqueue(new ToolkitPreviewInfo { Conflicts = [Review] });
        var sheet = Sheet(ToolkitSheetMode.Enable);
        sheet.Start();

        sheet.PrimaryCommand.Execute(null);

        Assert.True(sheet.IsConflictsStep);
        Assert.Equal(En.ToolkitConflictsChanged, sheet.Error);
        Assert.Single(sheet.Conflicts);
        Assert.False(sheet.CanPrimary);

        // The merge itself refuses in the same way: nothing written, the sheet stays.
        sheet.Conflicts[0].Variants[0].ChooseCommand.Execute(null);
        _actions.Previews.Enqueue(new ToolkitPreviewInfo());
        sheet.PrimaryCommand.Execute(null);
        _actions.Merged = new ToolkitMergeResult(false, [Lost]);
        var closed = false;
        sheet.Closed += (_, _) => closed = true;

        sheet.PrimaryCommand.Execute(null);

        Assert.False(closed);
        Assert.True(sheet.IsConflictsStep);
        Assert.Equal(["removed:local/work"], sheet.Conflicts.Select(row => row.Id));
    }

    [Fact]
    public void A_mass_removal_is_worded_by_its_folder_and_the_count()
    {
        _actions.Previews.Enqueue(new ToolkitPreviewInfo { Conflicts = [Lost] });
        var sheet = Sheet(ToolkitSheetMode.Enable);

        sheet.Start();

        var lost = Assert.Single(sheet.Conflicts);
        Assert.Equal(Texts.Fill(En.ToolkitMassRemoval, "[local/work]", 3), lost.Title);
        Assert.Equal([En.ToolkitVariantRemoveAll, Texts.Fill(En.ToolkitVariantRestore, "[local/work]")],
            lost.Variants.Select(variant => variant.Label));
        lost.Variants[1].ChooseCommand.Execute(null);
        Assert.False(lost.HasChosenText);
    }

    [Fact]
    public void A_subscription_joins_with_its_choices_and_a_refusal_keeps_the_sheet_with_the_reason()
    {
        _actions.Previews.Enqueue(new ToolkitPreviewInfo { Conflicts = [Review] });
        _actions.Previews.Enqueue(Changes);
        var sheet = Sheet(ToolkitSheetMode.Join, "build-box", "main");
        sheet.Start();
        sheet.Conflicts[0].Variants[0].ChooseCommand.Execute(null);
        sheet.PrimaryCommand.Execute(null);
        Assert.Equal(En.ToolkitConnectButton, sheet.PrimaryText);
        _actions.SetError = "the server is not connected";
        var closed = false;
        sheet.Closed += (_, _) => closed = true;

        sheet.PrimaryCommand.Execute(null);

        var set = Assert.Single(_actions.Sets);
        Assert.Equal(("build-box", "main", true), (set.Machine, set.Id, set.Connected));
        Assert.Equal(new Dictionary<string, string> { ["skills/review"] = "a" }, set.Choices);
        Assert.Equal("the server is not connected", sheet.Error);
        Assert.False(closed);
        Assert.Equal(("build-box", "main"), (_actions.Previewed[0].Machine, _actions.Previewed[0].Joining));
    }

    [Fact]
    public void Resolving_takes_the_open_conflicts_has_no_steps_and_applies_the_choices()
    {
        var sheet = new ToolkitMergeSheetViewModel(_actions, En, ToolkitSheetMode.Resolve, folder => folder)
        {
            Open = [Review, Lost]
        };
        var closed = false;
        sheet.Closed += (_, _) => closed = true;

        sheet.Start();

        Assert.Empty(_actions.Previewed);
        Assert.Empty(sheet.Steps);
        Assert.Equal(En.ToolkitResolveTitle, sheet.Title);
        Assert.Equal(En.ToolkitApplyButton, sheet.PrimaryText);
        sheet.Conflicts[0].Variants[2].ChooseCommand.Execute(null);
        Assert.False(sheet.CanPrimary);
        sheet.Conflicts[1].Variants[0].ChooseCommand.Execute(null);

        sheet.PrimaryCommand.Execute(null);

        Assert.Equal(new Dictionary<string, string> { ["skills/review"] = "gone", ["removed:local/work"] = "remove" },
            Assert.Single(_actions.Resolved));
        Assert.True(closed);
    }
}
