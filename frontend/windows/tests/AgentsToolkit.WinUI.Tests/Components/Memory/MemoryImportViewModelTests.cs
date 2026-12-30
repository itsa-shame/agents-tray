using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Memory;

public class MemoryImportViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly MemoryImportGroup Feedback = new(AgentKind.Claude, "acme-site", "feedback", 3, 2);
    private static readonly MemoryImportGroup Project = new(AgentKind.Claude, "acme-site", "project", 5, 5);

    private readonly FakeMemoryActions _actions = new();

    private MemoryImportViewModel Import()
    {
        return new MemoryImportViewModel(_actions, En);
    }

    [Fact]
    public async Task Looking_lists_the_groups_unticked_and_import_waits_for_a_tick()
    {
        _actions.Groups = [Feedback, Project];
        var import = Import();
        Assert.False(import.HasRows);
        Assert.False(import.ShowNone);

        await import.FindAsync();

        Assert.Equal(["memory-import:claude:acme-site:feedback", "memory-import:claude:acme-site:project"], import.Rows.Select(row => row.Id));
        Assert.Equal(Texts.Fill(En.MemoryImportGroup, "Claude", "acme-site", "feedback", 3, 2), import.Rows[0].Text);
        Assert.All(import.Rows, row => Assert.False(row.IsChecked));
        Assert.False(import.CanImport);
        Assert.False(import.ShowNone);

        import.Rows[1].ToggleCommand.Execute(null);

        Assert.True(import.CanImport);
    }

    [Fact]
    public async Task Another_agent_s_notes_about_no_project_read_as_for_all_projects_and_are_chosen_with_their_agent()
    {
        var handbook = new MemoryImportGroup(AgentKind.Codex, MemoryImportGroup.AllProjects, "handbook", 1, 1);
        var knowledge = new MemoryImportGroup(AgentKind.Antigravity, MemoryImportGroup.AllProjects, "knowledge", 2, 0);
        _actions.Groups = [Feedback, handbook, knowledge];
        var import = Import();
        await import.FindAsync();

        Assert.Equal(
            ["memory-import:claude:acme-site:feedback", "memory-import:codex:_global:handbook", "memory-import:antigravity:_global:knowledge"],
            import.Rows.Select(row => row.Id));
        Assert.Equal(Texts.Fill(En.MemoryImportGroup, "Codex", En.MemoryImportAllProjects, "handbook", 1, 1), import.Rows[1].Text);
        Assert.Equal("Antigravity · all projects · knowledge · notes: 2, new: 0", import.Rows[2].Text);

        import.Rows[1].ToggleCommand.Execute(null);
        await import.ImportAsync();

        Assert.Equal([new MemoryImportChoice(AgentKind.Codex, MemoryImportGroup.AllProjects, "handbook")], Assert.Single(_actions.Chosen));
    }

    [Fact]
    public async Task The_filter_shows_the_rows_that_hold_every_word_and_keeps_the_ticks_of_the_hidden_ones()
    {
        var handbook = new MemoryImportGroup(AgentKind.Codex, MemoryImportGroup.AllProjects, "handbook", 1, 1);
        _actions.Groups = [Feedback, Project, handbook];
        var import = Import();
        await import.FindAsync();
        Assert.Equal(import.Rows, import.VisibleRows);
        Assert.Equal("Ticked: 0 of 3", import.Ticked);

        import.Rows[2].ToggleCommand.Execute(null);
        import.Filter = "  ACME  project ";

        Assert.Equal(["memory-import:claude:acme-site:project"], import.VisibleRows.Select(row => row.Id));
        Assert.False(import.ShowNoMatch);
        Assert.Equal("Ticked: 1 of 3", import.Ticked);
        Assert.True(import.CanImport);

        import.Filter = "nothing-like-it";

        Assert.Empty(import.VisibleRows);
        Assert.True(import.ShowNoMatch);
        Assert.False(import.CanSelectAll);

        import.Filter = "";

        Assert.Equal(3, import.VisibleRows.Count);
        Assert.True(import.Rows[2].IsChecked);
    }

    [Fact]
    public async Task Select_all_ticks_the_shown_rows_and_then_reads_clear_selection()
    {
        var handbook = new MemoryImportGroup(AgentKind.Codex, MemoryImportGroup.AllProjects, "handbook", 1, 1);
        _actions.Groups = [Feedback, Project, handbook];
        var import = Import();
        Assert.False(import.CanSelectAll);
        await import.FindAsync();
        Assert.Equal(En.MemoryImportSelectAll, import.SelectAllText);

        import.Filter = "claude";
        import.SelectAllCommand.Execute(null);

        Assert.Equal([true, true, false], import.Rows.Select(row => row.IsChecked));
        Assert.Equal(En.MemoryImportClear, import.SelectAllText);
        Assert.Equal("Ticked: 2 of 3", import.Ticked);

        import.Filter = "";

        // One shown row is not ticked: the button selects again.
        Assert.Equal(En.MemoryImportSelectAll, import.SelectAllText);

        import.SelectAllCommand.Execute(null);
        import.SelectAllCommand.Execute(null);

        Assert.All(import.Rows, row => Assert.False(row.IsChecked));
        Assert.False(import.CanImport);
    }

    [Fact]
    public async Task Folders_without_notes_say_so()
    {
        var import = Import();

        await import.FindAsync();

        Assert.True(import.ShowNone);
        Assert.False(import.HasRows);
        Assert.False(import.HasError);
    }

    [Fact]
    public async Task Import_sends_the_ticked_groups_says_what_was_written_and_reads_again()
    {
        _actions.Groups = [Feedback, Project];
        _actions.Imported = new MemoryImportResult(2, 1, 0);
        var import = Import();
        await import.FindAsync();
        import.Rows[0].ToggleCommand.Execute(null);
        _actions.Groups = [Feedback with { New = 0 }, Project];

        await import.ImportAsync();

        Assert.Equal([new MemoryImportChoice(AgentKind.Claude, "acme-site", "feedback")], Assert.Single(_actions.Chosen));
        Assert.Equal(Texts.Fill(En.MemoryImportDone, 2, 1), import.Done);
        Assert.False(import.HasError);
        Assert.Equal(Texts.Fill(En.MemoryImportGroup, "Claude", "acme-site", "feedback", 3, 0), import.Rows[0].Text);
        Assert.All(import.Rows, row => Assert.False(row.IsChecked));
        Assert.False(import.CanImport);
    }

    [Fact]
    public async Task Notes_the_store_did_not_take_are_named_beside_what_was_written()
    {
        _actions.Groups = [Feedback];
        _actions.Imported = new MemoryImportResult(1, 0, 2) { Error = "the page is too large" };
        var import = Import();
        await import.FindAsync();
        import.Rows[0].ToggleCommand.Execute(null);

        await import.ImportAsync();

        Assert.Equal(Texts.Fill(En.MemoryImportDone, 1, 0), import.Done);
        Assert.Equal(Texts.Fill(En.MemoryImportFailed, 2, "the page is too large"), import.Error);
    }

    [Fact]
    public async Task An_import_whose_second_read_fails_is_still_told_and_follows_the_language()
    {
        _actions.Groups = [Feedback];
        _actions.Imported = new MemoryImportResult(3, 0, 0);
        var import = Import();
        await import.FindAsync();
        import.Rows[0].ToggleCommand.Execute(null);
        _actions.Groups = null;

        await import.ImportAsync();

        Assert.Equal(Texts.Fill(En.MemoryImportDone, 3, 0), import.Done);
        Assert.Equal($"{En.ActionError}: the folder cannot be read", import.Error);
        Assert.True(import.CanFind);

        var ru = Texts.For(Language.Ru);
        import.ShowTexts(ru);

        Assert.Equal(Texts.Fill(ru.MemoryImportDone, 3, 0), import.Done);
    }

    [Fact]
    public async Task A_refusal_shows_as_an_error_and_keeps_the_rows()
    {
        _actions.Groups = [Feedback];
        var import = Import();
        await import.FindAsync();
        import.Rows[0].ToggleCommand.Execute(null);
        _actions.Imported = null;

        await import.ImportAsync();

        Assert.Equal($"{En.ActionError}: the store is off", import.Error);
        Assert.False(import.HasDone);
        Assert.True(Assert.Single(import.Rows).IsChecked);
        Assert.True(import.CanFind);

        _actions.Groups = null;
        await import.FindAsync();

        Assert.Equal($"{En.ActionError}: the folder cannot be read", import.Error);
    }

    [Fact]
    public async Task A_new_language_keeps_the_ticks_and_a_stopped_store_forgets_what_was_found()
    {
        _actions.Groups = [Feedback, Project];
        var import = Import();
        await import.FindAsync();
        import.Rows[1].ToggleCommand.Execute(null);
        var ru = Texts.For(Language.Ru);

        import.ShowTexts(ru);

        Assert.Equal(Texts.Fill(ru.MemoryImportGroup, "Claude", "acme-site", "project", 5, 5), import.Rows[1].Text);
        Assert.False(import.Rows[0].IsChecked);
        Assert.True(import.Rows[1].IsChecked);

        import.Reset();

        Assert.False(import.HasRows);
        Assert.False(import.ShowNone);
        Assert.False(import.CanImport);
    }
}
