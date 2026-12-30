using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Folders.Helpers;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Folders;

public class FolderViewModelsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly Texts Ru = Texts.For(Language.Ru);

    private static FolderState Folder(FolderActivity activity)
    {
        return new FolderState("build-box", @"D:\Projects\site", "/home/agents-toolkit/projects/site-1", activity);
    }

    [Fact]
    public void A_mapping_is_worded_by_its_pause_then_problems_then_conflicts_then_activity()
    {
        var conflict = new FolderConflict("a.txt", FolderConflictKind.BothCreated, new FolderSide(FolderEntryKind.File),
            new FolderSide(FolderEntryKind.File));
        var problem = new FolderProblem(FolderProblemKind.History, "");

        Assert.Equal(new("paused: the server is unreachable", StateLevel.Caution),
            FolderStates.Status(Folder(FolderActivity.Paused) with { Problems = [problem] }, En));
        Assert.Equal(new("problem", StateLevel.Critical),
            FolderStates.Status(Folder(FolderActivity.InStep) with { Problems = [problem], Conflicts = [conflict] }, En));
        Assert.Equal(new("3 конфликта", StateLevel.Critical),
            FolderStates.Status(Folder(FolderActivity.InStep) with { Conflicts = [conflict, conflict, conflict] }, Ru));
        Assert.Equal(new("2 conflicts", StateLevel.Critical), FolderStates.Status(Folder(FolderActivity.InStep) with
        {
            Conflicts = [conflict], Problems = [new FolderProblem(FolderProblemKind.Diverged, "") { Ref = "refs/heads/main" }]
        }, En));
        Assert.Equal(new("in step", StateLevel.Normal), FolderStates.Status(Folder(FolderActivity.InStep), En));
        Assert.Equal(new("sending the history", StateLevel.Busy),
            FolderStates.Status(Folder(FolderActivity.Preparing) with { Preparing = FolderPreparation.History }, En));
    }

    [Fact]
    public void A_pass_s_progress_reads_as_files_and_sizes_and_as_a_fraction()
    {
        var progress = new FolderProgress(120, 3_400_000) { TotalFiles = 300, TotalBytes = 12_000_000 };

        Assert.Equal("copying: files: 120 of 300 · 3.4 MB of 12 MB",
            FolderStates.Status(Folder(FolderActivity.FirstPass) with { Progress = progress }, En).Text);
        Assert.Equal(28.33, FolderStates.Percent(progress)!.Value, 2);
        Assert.Equal(40, FolderStates.Percent(new FolderProgress(120, 0) { TotalFiles = 300 }));
        Assert.Null(FolderStates.Percent(new FolderProgress(120, 0)));
        Assert.Equal("files: 120", FolderStates.Progress(new FolderProgress(120, 0), En));
        Assert.Equal("загрузка Mutagen: 12,5 МБ из 97 МБ", FolderStates.PreparingText(Folder(FolderActivity.Preparing) with
        {
            Preparing = FolderPreparation.Download,
            Progress = new FolderProgress(0, 12_500_000) { TotalBytes = 97_000_000 }
        }, Ru));
    }

    [Fact]
    public void Own_patterns_read_one_a_line_and_the_first_that_does_not_read_is_named()
    {
        var patterns = IgnoreLines.Patterns(" .env \n\n*.log\n.env\n!keep.log");

        Assert.Equal([".env", "*.log", "!keep.log"], patterns);
        Assert.Null(IgnoreLines.FirstInvalid(patterns));
        Assert.Equal("[unclosed", IgnoreLines.FirstInvalid(["ok", "[unclosed", "!"]));
        Assert.Equal(".env\n*.log", IgnoreLines.Text([".env", "*.log"]));
    }

    [Fact]
    public void Lines_a_text_box_ends_with_a_carriage_return_are_lines_too()
    {
        // WinUI's TextBox keeps a line break as "\r", whatever was typed or set.
        Assert.Equal(["*.log", "[broken"], IgnoreLines.Patterns("*.log\r[broken"));
        Assert.Equal(["*.log", "bin/"], IgnoreLines.Patterns("*.log\r\nbin/\r"));
        Assert.Equal("[broken", IgnoreLines.FirstInvalid(IgnoreLines.Patterns("*.log\r[broken")));
    }

    [Fact]
    public void The_review_recommends_lf_unless_uncommitted_changes_refuse_it()
    {
        var review = new FolderReview("build-box", @"D:\Projects\site", true) { Crlf = new CrlfFacts(412, false) };
        var blocked = review with { Crlf = new CrlfFacts(412, true) };

        var recommended = new FolderReviewViewModel(review, "build box", true, En);
        var refused = new FolderReviewViewModel(blocked, "build box", true, En);
        refused.ChooseLfCommand.Execute(null);

        Assert.Equal(LineEndingChoice.Lf, recommended.LineEndings);
        Assert.Equal(LineEndingChoice.Crlf, refused.LineEndings);
        Assert.True(refused.LfBlocked);
        Assert.Equal("Copy and start", recommended.ConfirmText);
        Assert.Contains("412", recommended.CrlfText, StringComparison.Ordinal);
    }

    [Fact]
    public void The_review_s_answers_carry_the_typed_patterns_and_refuse_one_that_does_not_read()
    {
        var plain = new FolderReview("build-box", @"D:\Projects\notes", false) { Ignores = FolderIgnores.Default };
        var review = new FolderReviewViewModel(plain, "build box", false, En);
        FolderAnswers? confirmed = null;
        review.Confirmed += (_, answers) => confirmed = answers;

        review.OwnPatterns = ".env\n[broken";
        review.ConfirmCommand.Execute(null);
        Assert.Null(confirmed);
        Assert.Equal("Not a pattern: [broken", review.Error);

        review.OwnPatterns = ".env\nbuild/";
        review.ConfirmCommand.Execute(null);
        Assert.Equal(new FolderAnswers([".env", "build/"], LineEndingChoice.None), confirmed);
        Assert.Equal("Copy", review.ConfirmText);
    }

    [Fact]
    public void The_details_list_conflicts_and_diverged_branches_and_resolve_each_by_its_key()
    {
        var actions = new FakeFolderActions();
        var details = new FolderDetailsViewModel(actions, En, _ => { });
        var conflict = new FolderConflict("README.md", FolderConflictKind.BothChanged, new FolderSide(FolderEntryKind.File),
            new FolderSide(FolderEntryKind.File));
        var diverged = new FolderProblem(FolderProblemKind.Diverged, "") { Ref = "refs/heads/main" };
        var halted = new FolderProblem(FolderProblemKind.Halted, "root emptied");

        details.Show(Folder(FolderActivity.InStep) with { Conflicts = [conflict], Problems = [diverged, halted] }, En, Now, TimeZoneInfo.Utc);
        details.Conflicts[0].KeepServer.Execute(details.Conflicts[0].Key);
        details.Conflicts[1].KeepLocal.Execute(details.Conflicts[1].Key);

        Assert.Equal(["conflict:README.md", "diverged:refs/heads/main"], details.Conflicts.Select(row => row.Id));
        Assert.StartsWith("main moved on both sides", details.Conflicts[1].Text, StringComparison.Ordinal);
        Assert.Equal([En.FolderProblemHalted], details.Problems.Select(row => row.Text));
        Assert.Equal(
        [
            new FolderResolution(FolderKeep.Server) { Path = "README.md" },
            new FolderResolution(FolderKeep.Local) { Ref = "refs/heads/main" }
        ], actions.Resolved);
    }

    [Fact]
    public void The_patterns_sheet_keeps_typed_patterns_over_an_update_checks_them_and_closes_once_saved()
    {
        var actions = new FakeFolderActions();
        var sheets = new List<SheetViewModel>();
        var details = new FolderDetailsViewModel(actions, En, sheets.Add);
        var folder = Folder(FolderActivity.InStep) with { Ignores = [".env"] };
        details.Show(folder, En, Now, TimeZoneInfo.Utc);
        Assert.Equal("Own patterns: 1", details.IgnoresSummary);

        details.OpenPatternsCommand.Execute(null);
        var sheet = Assert.IsType<PatternsSheetViewModel>(Assert.Single(sheets));
        var closed = false;
        sheet.Closed += (_, _) => closed = true;
        Assert.False(sheet.CanPrimary);

        details.Ignores = ".env\n*.tmp";
        details.Show(folder with { Activity = FolderActivity.Syncing }, En, Now, TimeZoneInfo.Utc);
        Assert.Equal(".env\n*.tmp", details.Ignores);
        Assert.True(sheet.CanPrimary);

        details.Ignores = "[x";
        sheet.PrimaryCommand.Execute(null);
        Assert.Equal("Not a pattern: [x", details.IgnoresError);
        Assert.Empty(actions.Saved);
        Assert.False(closed);

        details.Ignores = ".env\n*.tmp";
        sheet.PrimaryCommand.Execute(null);
        Assert.Equal([".env", "*.tmp"], actions.Saved.Single());
        Assert.True(closed);
    }

    [Fact]
    public void Cancel_in_the_patterns_sheet_drops_what_was_typed()
    {
        var sheets = new List<SheetViewModel>();
        var details = new FolderDetailsViewModel(new FakeFolderActions(), En, sheets.Add);
        details.Show(Folder(FolderActivity.InStep) with { Ignores = [".env"] }, En, Now, TimeZoneInfo.Utc);
        details.OpenPatternsCommand.Execute(null);

        details.Ignores = "[x";
        sheets.Single().CloseCommand.Execute(null);

        Assert.Equal(".env", details.Ignores);
        Assert.False(details.IgnoresChanged);
        Assert.Null(details.IgnoresError);
    }
}
