using AgentsToolkit.Core.Services.Memory.Import.Codex;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Tests.Services.Memory.Import.Codex;

/// <summary>Codex's generated memories read from a scratch home.</summary>
public sealed class CodexMemorySourceTests
{
    /// <summary>A session's summary as Codex writes it: the header, an empty line, the text.</summary>
    private const string Session =
        "thread_id: 11111111-2222-4333-8444-555555555555\nupdated_at: 2026-03-04T05:06:07+00:00\n" +
        "rollout_path: /home/user/.codex/sessions/2026/03/04/rollout-1.jsonl\ncwd: /home/user/site\ngit_branch: main\n\n" +
        "# Deploy script\n\nThe deploy runs from the release branch.\n";

    [Fact]
    public void A_home_without_memories_has_no_notes()
    {
        using var temp = new TempDir();
        Directory.CreateDirectory(temp.Combine("codex", "sessions"));

        Assert.Empty(new CodexMemorySource().Read(temp.Combine("codex")));
        Assert.Empty(new CodexMemorySource().Read(temp.Combine("missing")));
    }

    [Fact]
    public void The_handbook_and_the_summary_are_about_no_project_and_the_pipeline_s_own_files_are_left_out()
    {
        using var temp = new TempDir();
        temp.Write(Path.Combine("codex", "memories", "MEMORY.md"), "# Handbook\n\nUse the staging database.\n");
        temp.Write(Path.Combine("codex", "memories", "memory_summary.md"), "Works on the site.\n");
        temp.Write(Path.Combine("codex", "memories", "raw_memories.md"), "## Thread `1`\n");
        temp.Write(Path.Combine("codex", "memories", "phase2_workspace_diff.md"), "diff\n");
        temp.Write(Path.Combine("codex", "memories", "skills", "deploy", "SKILL.md"), "---\nname: deploy\n---\n");
        temp.Write(Path.Combine("codex", "memories", "empty.md"), " \n");

        var notes = new CodexMemorySource().Read(temp.Combine("codex"));

        Assert.Equal([("handbook", "MEMORY"), ("summary", "memory_summary")], notes.Select(note => (note.Type, note.Slug)));
        Assert.All(notes, note =>
        {
            Assert.Null(note.WorkingFolder);
            Assert.Equal(MemoryImportGroup.AllProjects, note.FallbackProject);
            Assert.False(note.Rule);
        });
        Assert.Equal("# Handbook\n\nUse the staging database.\n", notes[0].Body);
    }

    [Fact]
    public void A_session_s_summary_names_its_working_folder_and_its_time_in_the_header()
    {
        var note = CodexMemorySource.ParseSession("/x/2026-03-04T05-06-07-ab12-deploy-script.md", Session, DateTime.UnixEpoch);

        Assert.Equal(("session", "/home/user/site", "2026-03-04T05-06-07-ab12-deploy-script", "Branch main."),
            (note.Type, note.WorkingFolder, note.Slug, note.Description));
        Assert.Equal(new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc), note.Written);
        Assert.Equal("# Deploy script\n\nThe deploy runs from the release branch.\n", note.Body);
    }

    [Fact]
    public void A_summary_file_without_a_header_is_all_text_and_about_no_project()
    {
        var note = CodexMemorySource.ParseSession("/x/plain.md", "# Deploy script\n\nNothing before it.\n", DateTime.UnixEpoch);

        Assert.Null(note.WorkingFolder);
        Assert.Equal(MemoryImportGroup.AllProjects, note.FallbackProject);
        Assert.Equal("# Deploy script\n\nNothing before it.\n", note.Body);
        Assert.Equal(DateTime.UnixEpoch, note.Written);
    }

    [Fact]
    public void A_file_both_layouts_hold_counts_once_the_one_written_last()
    {
        using var temp = new TempDir();
        temp.Write(Path.Combine("codex", "memories", "MEMORY.md"), "older\n");
        temp.Write(Path.Combine("codex", "memories_v2", "MEMORY.md"), "newer\n");
        File.SetLastWriteTimeUtc(temp.Combine("codex", "memories", "MEMORY.md"), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.SetLastWriteTimeUtc(temp.Combine("codex", "memories_v2", "MEMORY.md"), new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
        temp.Write(Path.Combine("codex", "memories_v2", "rollout_summaries", "one.md"), Session);

        var notes = new CodexMemorySource().Read(temp.Combine("codex"));

        Assert.Equal(["newer\n", "# Deploy script\n\nThe deploy runs from the release branch.\n"], notes.Select(note => note.Body));
    }
}
