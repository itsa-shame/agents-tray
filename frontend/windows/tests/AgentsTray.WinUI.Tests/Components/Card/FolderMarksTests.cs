using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Folders;
using AgentsTray.Domain.Sessions;
using AgentsTray.WinUI.Components.Card.Helpers;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Tests.Components.Card;

public class FolderMarksTests
{
    private const string Copy = "/home/agents-tray/projects/site-0a1b2c3d";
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
            LocalFolder = "/home/user/notes", ServerFolder = "/home/agents-tray/projects/notes-12345678"
        }];

        Assert.Equal("/home/user/Projects/site", FolderMarks.MappingOf(folders, ServerSession())!.LocalFolder);
        Assert.Null(FolderMarks.MappingOf(folders, ServerSession("/home/agents-tray/elsewhere")));
        Assert.Null(FolderMarks.MappingOf(folders, ServerSession() with { MachineId = null }));
    }

    [Fact]
    public void Paused_comes_first_then_a_problem_then_conflicts_then_what_it_does()
    {
        var conflict = new FolderConflict("a.txt", FolderConflictKind.BothChanged, new FolderSide(FolderEntryKind.File),
            new FolderSide(FolderEntryKind.File));
        var problem = new FolderProblem(FolderProblemKind.Diverged, "main moved on both sides");

        Assert.Equal("files: paused", FolderMarks.Text(Folder(FolderActivity.Paused) with { Problems = [problem] }, En));
        Assert.Equal("files: problem", FolderMarks.Text(Folder(FolderActivity.InStep) with
        {
            Problems = [problem], Conflicts = [conflict]
        }, En));
        Assert.Equal("files: conflicts", FolderMarks.Text(Folder(FolderActivity.Syncing) with { Conflicts = [conflict] }, En));
        Assert.Equal("files: preparing", FolderMarks.Text(Folder(FolderActivity.Preparing), En));
        Assert.Equal("files: copying", FolderMarks.Text(Folder(FolderActivity.FirstPass), En));
        Assert.Equal("files: stopped", FolderMarks.Text(Folder(FolderActivity.Stopped), En));
        Assert.Equal("файлы: копирование", FolderMarks.Text(Folder(FolderActivity.FirstPass), Ru));
        Assert.Null(FolderMarks.Text(Folder(FolderActivity.InStep), En));
        Assert.Null(FolderMarks.Text(Folder(FolderActivity.Syncing), En));
        Assert.Null(FolderMarks.Text(null, En));
    }

    [Fact]
    public void The_row_s_details_carry_the_mark_after_detached()
    {
        var row = CardRows.Session(ServerSession() with { Detached = true, Launch = "0123456789abcdef0123456789abcdef" },
            En, AccountsState.Initial(Now), folder: Folder(FolderActivity.FirstPass));

        Assert.EndsWith("· detached · files: copying", row.Details, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_the_review_s_screen_the_proposed_patterns_are_taken_and_crlf_is_kept()
    {
        var repository = new FolderReview("build", "/home/user/Projects/site", true) { Crlf = new CrlfFacts(12, true) };
        var plain = new FolderReview("build", "/home/user/notes", false) { Ignores = FolderIgnores.Default };

        Assert.Equal(new FolderAnswers([], LineEndingChoice.Crlf), FolderMarks.DefaultAnswers(repository));
        Assert.Equal(new FolderAnswers(FolderIgnores.Default, LineEndingChoice.None), FolderMarks.DefaultAnswers(plain));
    }
}
