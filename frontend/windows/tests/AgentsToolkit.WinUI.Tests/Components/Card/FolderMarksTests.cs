using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Card.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Card;

public class FolderMarksTests
{
    private const string Copy = "/home/agents-toolkit/projects/site-0a1b2c3d";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly Texts Ru = Texts.For(Language.Ru);

    private static ActiveSession ServerSession(string cwd = Copy)
    {
        return new ActiveSession(4242, "abc", "Fixing tests", SessionStatus.Idle, cwd, "main", 41, 412_000, 1_000_000,
            "claude-opus-5-5", Now, 777) { MachineId = "build" };
    }

    private static FolderState Folder(FolderActivity activity)
    {
        return new FolderState("build", "/home/user/Projects/site", Copy, activity);
    }

    [Fact]
    public void A_server_s_session_finds_the_mapping_whose_copy_is_its_folder()
    {
        IReadOnlyList<FolderState> folders = [Folder(FolderActivity.InStep), Folder(FolderActivity.Paused) with
        {
            LocalFolder = "/home/user/notes", ServerFolder = "/home/agents-toolkit/projects/notes-12345678"
        }];

        Assert.Equal("/home/user/Projects/site", FolderMarks.MappingOf(folders, ServerSession())!.LocalFolder);
        Assert.Null(FolderMarks.MappingOf(folders, ServerSession("/home/agents-toolkit/elsewhere")));
        Assert.Null(FolderMarks.MappingOf(folders, ServerSession() with { MachineId = null }));
    }

    [Fact]
    public void Paused_comes_first_then_a_problem_then_conflicts_then_what_it_does()
    {
        var conflict = new FolderConflict("a.txt", FolderConflictKind.BothChanged, new FolderSide(FolderEntryKind.File),
            new FolderSide(FolderEntryKind.File));
        var problem = new FolderProblem(FolderProblemKind.History, "fetch failed");
        var diverged = new FolderProblem(FolderProblemKind.Diverged, "") { Ref = "refs/heads/main" };

        Assert.Equal("files: paused", FolderMarks.Text(Folder(FolderActivity.Paused) with { Problems = [problem] }, En));
        Assert.Equal("files: problem", FolderMarks.Text(Folder(FolderActivity.InStep) with
        {
            Problems = [problem], Conflicts = [conflict]
        }, En));
        Assert.Equal("files: conflicts", FolderMarks.Text(Folder(FolderActivity.Syncing) with { Conflicts = [conflict] }, En));
        Assert.Equal("files: conflicts", FolderMarks.Text(Folder(FolderActivity.InStep) with { Problems = [diverged] }, En));
        Assert.Equal("files: preparing", FolderMarks.Text(Folder(FolderActivity.Preparing), En));
        Assert.Equal("files: copying", FolderMarks.Text(Folder(FolderActivity.FirstPass), En));
        Assert.Equal("files: stopped", FolderMarks.Text(Folder(FolderActivity.Stopped), En));
        Assert.Equal("файлы: копирование", FolderMarks.Text(Folder(FolderActivity.FirstPass), Ru));
        Assert.Null(FolderMarks.Text(Folder(FolderActivity.InStep), En));
        Assert.Null(FolderMarks.Text(Folder(FolderActivity.Syncing), En));
        Assert.Null(FolderMarks.Text(null, En));
    }

    [Fact]
    public void The_row_s_details_carry_the_mark_first_where_a_narrow_card_does_not_cut_it_off()
    {
        var row = CardRows.Session(ServerSession() with { Detached = true, Launch = "0123456789abcdef0123456789abcdef" },
            En, AccountsState.Initial(Now), folder: Folder(FolderActivity.FirstPass));

        Assert.StartsWith("files: copying · ", row.Details, StringComparison.Ordinal);
        Assert.EndsWith("· detached", row.Details, StringComparison.Ordinal);
    }

    [Fact]
    public void Conflicts_and_a_diverged_branch_want_resolving_and_other_problems_do_not()
    {
        var conflict = new FolderConflict("README.md", FolderConflictKind.BothChanged, new FolderSide(FolderEntryKind.File),
            new FolderSide(FolderEntryKind.File));
        var diverged = new FolderProblem(FolderProblemKind.Diverged, "") { Ref = "refs/heads/main" };

        Assert.True(FolderMarks.NeedsResolving(Folder(FolderActivity.InStep) with { Conflicts = [conflict] }));
        Assert.True(FolderMarks.NeedsResolving(Folder(FolderActivity.InStep) with { Problems = [diverged] }));
        Assert.False(FolderMarks.NeedsResolving(Folder(FolderActivity.InStep) with
        {
            Problems = [new FolderProblem(FolderProblemKind.History, "fetch failed")]
        }));
        Assert.False(FolderMarks.NeedsResolving(null));
    }
}
