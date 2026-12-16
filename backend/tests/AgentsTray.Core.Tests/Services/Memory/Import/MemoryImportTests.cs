using System.Runtime.InteropServices;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Memory.Import;
using AgentsTray.Core.Services.Memory.Store;
using AgentsTray.Domain.Memory;

namespace AgentsTray.Core.Tests.Services.Memory.Import;

/// <summary>Claude Code's own notes read from a scratch configuration folder and written into the store by its program.</summary>
public sealed class MemoryImportTests
{
    private const string Feedback =
        "---\nname: sql-style\ndescription: Write SQL in lowercase\nmetadata:\n  node_type: memory\n  type: feedback\n---\n\nUse acronyms as aliases.\n";

    private const string Project = "---\nname: release plan\ndescription: \"What ships: next\"\ntype: project\n---\nThe API first.\n";

    private static MemoryFiles Files(TempDir temp)
    {
        return new MemoryFiles(temp.Combine("memory"), MemoryRelease.For(HostOs.Linux, Architecture.X64)!);
    }

    /// <summary>
    ///     A Claude folder with two projects: one whose session names a working folder that is there (the store's
    ///     program is asked for its project), one without a session file.
    /// </summary>
    private static string Claude(TempDir temp)
    {
        var site = temp.Combine("Projects", "site");
        Directory.CreateDirectory(site);
        temp.Write(Path.Combine("claude", "projects", "D--Projects-site", "memory", "sql-style.md"), Feedback);
        temp.Write(Path.Combine("claude", "projects", "D--Projects-site", "memory", "Release Plan.md"), Project);
        temp.Write(Path.Combine("claude", "projects", "D--Projects-site", "memory", "MEMORY.md"), "- [sql](sql-style.md)\n");
        temp.Write(Path.Combine("claude", "projects", "D--Projects-site", "1.jsonl"),
            "{\"type\":\"summary\"}\n{\"type\":\"user\",\"cwd\":" + System.Text.Json.JsonSerializer.Serialize(site) + "}\n");
        temp.Write(Path.Combine("claude", "projects", "C--Old-place", "memory", "note.md"), "No frontmatter at all.\n");
        temp.Write(Path.Combine("claude", "projects", "C--Empty", "memory", "MEMORY.md"), "");
        return temp.Combine("claude");
    }

    /// <summary>The store's program: names the project of a folder, and takes pages unless told to refuse.</summary>
    private static FakeRunner Store(bool refuses = false)
    {
        return new FakeRunner((spec, _) => spec.Arguments.Contains("--check-capture")
            ? FakeRunner.Ok("""{"scope":{"project":null,"identity":"github.com/acme/site"}}""")
            : refuses
                ? new CommandResult(1, "", "Error: writing page via server\nCaused by: connection refused\n")
                : FakeRunner.Ok("wrote"));
    }

    [Fact]
    public void A_note_is_read_with_its_type_at_the_top_or_under_metadata()
    {
        var feedback = ClaudeMemoryReader.Parse("p", "/x/sql-style.md", Feedback, DateTime.UnixEpoch);
        var project = ClaudeMemoryReader.Parse("p", "/x/Release Plan.md", Project.Replace("\n", "\r\n"), DateTime.UnixEpoch);
        var plain = ClaudeMemoryReader.Parse("p", "/x/note.md", "No frontmatter at all.\n", DateTime.UnixEpoch);

        Assert.Equal(("feedback", "sql-style", "Write SQL in lowercase", "Use acronyms as aliases.\n"),
            (feedback.Type, feedback.Name, feedback.Description, feedback.Body));
        Assert.Equal(("project", "release plan", "What ships: next", "The API first.\n"),
            (project.Type, project.Name, project.Description, project.Body));
        Assert.Equal(("other", "note", "", "No frontmatter at all.\n"), (plain.Type, plain.Name, plain.Description, plain.Body));
    }

    [Fact]
    public void The_preview_groups_the_notes_by_the_store_s_project_and_the_type_and_leaves_the_index_out()
    {
        using var temp = new TempDir();
        var runner = Store();
        var import = new MemoryImport(Files(temp), runner, new MemoryImportLedger(temp.Combine("memory", "imports.json")));

        var groups = import.Preview([Claude(temp), Claude(temp)]);

        Assert.Equal(
        [
            new MemoryImportGroup("acme-site", "feedback", 1, 1), new MemoryImportGroup("acme-site", "project", 1, 1),
            new MemoryImportGroup("C--Old-place", "other", 1, 1)
        ], groups);
        // The program is asked once for the one working folder that is there.
        Assert.Single(runner.Calls, call => call.Spec.Arguments.Contains("--check-capture"));
        Assert.False(File.Exists(temp.Combine("memory", "imports.json")));
    }

    [Fact]
    public void The_chosen_groups_are_written_by_the_store_s_program_and_a_second_import_changes_nothing()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        var runner = Store();
        var ledger = temp.Combine("memory", "imports.json");
        var import = new MemoryImport(files, runner, new MemoryImportLedger(ledger));
        var claude = Claude(temp);
        MemoryImportChoice[] chosen = [new("acme-site", "feedback"), new("acme-site", "project")];

        var first = import.Import([claude], chosen);

        Assert.Equal(new MemoryImportResult(2, 0, 0), first);
        var writes = runner.Calls.Where(call => call.Spec.Arguments.Contains("write-page")).ToList();
        Assert.Equal(2, writes.Count);
        Assert.Equal(
        [
            "--data-dir", files.DataDir, "write-page", "--workspace", "default", "--project", "acme-site", "--path",
            "imported/claude/release-plan.md", "--kind", "fact", "--tag", "claude-memory", "--tag", "project", "--title",
            "release plan", "--body", "-"
        ], writes[0].Spec.Arguments);
        Assert.StartsWith("What ships: next\n\nThe API first.\n\n_Imported from Claude Code's memory (project), written ",
            writes[0].Input);
        Assert.Contains("imported/claude/sql-style.md", writes[1].Spec.Arguments);
        Assert.Equal("rule", writes[1].Spec.Arguments[writes[1].Spec.Arguments.ToList().IndexOf("--kind") + 1]);
        Assert.Equal(files.HomeDir, writes[0].Spec.Environment[MemoryVariables.Home]);

        var second = new MemoryImport(files, runner, new MemoryImportLedger(ledger)).Import([claude], chosen);

        Assert.Equal(new MemoryImportResult(0, 2, 0), second);
        Assert.Equal(2, runner.Calls.Count(call => call.Spec.Arguments.Contains("write-page")));
        Assert.Equal([0, 0, 1], import.Preview([claude]).Select(group => group.New));
    }

    [Fact]
    public void A_note_that_changed_since_its_import_is_written_again()
    {
        using var temp = new TempDir();
        var runner = Store();
        var import = new MemoryImport(Files(temp), runner, new MemoryImportLedger(temp.Combine("memory", "imports.json")));
        var claude = Claude(temp);
        MemoryImportChoice[] chosen = [new("acme-site", "feedback")];
        import.Import([claude], chosen);

        temp.Write(Path.Combine("claude", "projects", "D--Projects-site", "memory", "sql-style.md"),
            Feedback + "And keywords in lowercase too.\n");

        Assert.Equal(new MemoryImportResult(1, 0, 0), import.Import([claude], chosen));
    }

    [Fact]
    public void A_note_the_store_refuses_is_counted_told_and_tried_again_next_time()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        var ledger = new MemoryImportLedger(temp.Combine("memory", "imports.json"));
        var claude = Claude(temp);
        MemoryImportChoice[] chosen = [new("acme-site", "feedback")];

        var refused = new MemoryImport(files, Store(true), ledger).Import([claude], chosen);

        Assert.Equal((0, 0, 1), (refused.Written, refused.Unchanged, refused.Failed));
        Assert.Equal("writing page via server: connection refused", refused.Error);
        Assert.Equal(new MemoryImportResult(1, 0, 0), new MemoryImport(files, Store(), ledger).Import([claude], chosen));
    }

    [Fact]
    public void The_program_s_failure_is_told_as_its_error_and_its_first_cause()
    {
        // As the program prints it while no store answers.
        const string unreachable = "\u001b[31mError: writing page via server\u001b[0m\n\nCaused by:\n" +
                                   "    0: could not reach http://127.0.0.1:49374/admin/write-page.\n" +
                                   "       AI_MEMORY_SERVER_URL is NOT set; the CLI defaulted to it.\n" +
                                   "    1: error sending request for url (http://127.0.0.1:49374/admin/write-page)\n" +
                                   "    2: client error (Connect)\n";

        Assert.Equal("writing page via server: could not reach http://127.0.0.1:49374/admin/write-page.",
            MemoryImport.Failure(unreachable, 1));
        Assert.Equal("unknown kind 'note'", MemoryImport.Failure("Error: unknown kind 'note'\n", 1));
        Assert.Equal("the page is too large", MemoryImport.Failure("the page is too large", 2));
        Assert.Equal("exit code 3", MemoryImport.Failure(" \n", 3));
    }
}
