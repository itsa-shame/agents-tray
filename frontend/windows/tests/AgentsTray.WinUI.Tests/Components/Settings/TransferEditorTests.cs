using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Tests.Components.Settings;

/// <summary>
///     The copy to another agent under the agents table: a target, the kinds' ticks filtering the preview's changes
///     with their notes, then what the copy did.
/// </summary>
public class TransferEditorTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly TransferReport Preview = new(
    [
        new TransferChange(TransferKind.Skills, "deploy", SyncChangeKind.Replaced, "main")
        {
            Notes =
            [
                new TransferNote(TransferNoteKind.AgentOnlyFields, "allowed-tools, context"),
                new TransferNote(TransferNoteKind.ShellInjection)
            ]
        },
        new TransferChange(TransferKind.Rules, "api", SyncChangeKind.Added, "main")
        {
            Notes = [new TransferNote(TransferNoteKind.ScopeLost), new TransferNote(TransferNoteKind.TooLarge, "32768")]
        },
        new TransferChange(TransferKind.Servers, "feed", SyncChangeKind.Added, "main")
        {
            Skipped = true, Notes = [new TransferNote(TransferNoteKind.Unsupported)]
        },
        new TransferChange(TransferKind.Instructions, "", SyncChangeKind.Added, "main")
    ], null);

    private readonly List<string> _chosen = [];

    [Fact]
    public void A_form_just_opened_offers_its_targets_and_nothing_to_copy()
    {
        var editor = Opened();

        Assert.Equal("From Main to a subscription of another agent", editor.Title);
        Assert.Equal(["Work (Codex)", "Lab (Antigravity)"], editor.Targets.Select(target => target.Text));
        Assert.Equal("", editor.SelectedTarget);
        Assert.Empty(editor.Kinds);
        Assert.False(editor.CanApply);
        Assert.False(editor.ShowNothing);
        Assert.Equal(En.Cancel, editor.CloseText);

        editor.ChooseTargetCommand.Execute("work");
        Assert.Equal(["work"], _chosen);
    }

    [Fact]
    public void The_ticked_kinds_list_their_changes_with_what_the_target_will_not_honour()
    {
        var editor = Aimed();

        editor.Show(Preview, Lines);

        Assert.Equal("work", editor.SelectedTarget);
        Assert.Equal([true, true, true, false], editor.Kinds.Select(kind => kind.IsChecked));
        Assert.Equal("Instructions for every project (CLAUDE.md → AGENTS.md)", editor.Kinds[3].Text);
        Assert.Equal(
        [
            "replaced · skill deploy",
            "    Codex does not read: allowed-tools, context",
            "    runs a shell command as it loads (!`…`), which only Claude Code does; Codex gets the command as text",
            "added · rule api",
            "    Codex will read it in every session: there it cannot be tied to some files or loaded on demand",
            "    longer than Codex reads (32768 bytes): the end will be cut off",
            "left out · MCP server feed",
            "    Codex cannot connect to a server of this kind (HTTP + SSE)"
        ], editor.Changes);
        Assert.True(editor.CanApply);
        Assert.Equal([TransferKind.Skills, TransferKind.Rules, TransferKind.Servers], editor.Chosen);

        editor.Kinds[3].ToggleCommand.Execute(null);
        Assert.Equal("added · instructions", editor.Changes[^1]);
    }

    [Fact]
    public void Kinds_that_write_nothing_cannot_be_copied()
    {
        var editor = Aimed();
        editor.Show(Preview, Lines);

        editor.Kinds[0].ToggleCommand.Execute(null);
        editor.Kinds[1].ToggleCommand.Execute(null);

        // Only the server that is left out remains listed: there is nothing to write.
        Assert.Equal(2, editor.Changes.Count);
        Assert.False(editor.CanApply);
        Assert.False(editor.ShowNothing);
        editor.Kinds[2].ToggleCommand.Execute(null);
        Assert.True(editor.ShowNothing);
    }

    [Fact]
    public void A_finished_copy_says_what_it_wrote_and_where_the_backup_went_and_cannot_run_again()
    {
        var editor = Aimed();
        editor.Show(Preview, Lines);

        editor.Finish(new TransferReport(Preview.Changes.Take(3).ToList(), @"C:\Users\user\data\sync-backups\1"));

        Assert.Equal(Texts.Fill(En.TransferDone, 2, @"C:\Users\user\data\sync-backups\1"), editor.Done);
        Assert.Equal(En.Close, editor.CloseText);
        Assert.False(editor.CanApply);
        Assert.False(editor.ShowNothing);
    }

    [Fact]
    public void A_failed_preview_is_told_and_another_target_starts_clean()
    {
        var editor = Aimed();

        editor.Fail("That didn't work: no folder");

        Assert.True(editor.HasError);
        Assert.False(editor.CanApply);
        editor.Aim("lab", "help", kind => kind.ToString());
        Assert.False(editor.HasError);
        Assert.Equal("lab", editor.SelectedTarget);
        Assert.Empty(editor.Changes);
    }

    private TransferEditor Opened()
    {
        var editor = new TransferEditor(En, () => Task.CompletedTask, () => { }, _chosen.Add);
        editor.Open(En, Texts.Fill(En.TransferTitle, "Main"),
            [new SelectOption("work", "Work (Codex)"), new SelectOption("lab", "Lab (Antigravity)")]);
        return editor;
    }

    private TransferEditor Aimed()
    {
        var editor = Opened();
        editor.Aim("work", "help", kind => En.TransferKindName(kind, AgentKind.Claude, AgentKind.Codex));
        return editor;
    }

    private static IReadOnlyList<string> Lines(TransferChange change)
    {
        return En.TransferLines(change, AgentKind.Codex, id => id, false);
    }
}
