using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

/// <summary>The sync with the master under the agents table: the ticks filter the preview's changes, then what it did.</summary>
public class SyncEditorTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly SeedItem Settings = new("claude-settings", "settings.json", false);
    private static readonly SeedItem Rules = new("claude-rules", "rules", true);

    private static readonly SyncReport Preview = new([
        new SyncChange("claude-rules", "rules/sql.md", SyncChangeKind.Added),
        new SyncChange("claude-settings", "settings.json", SyncChangeKind.Replaced)
    ], null) { Items = [Settings, Rules] };

    [Fact]
    public void The_ticked_items_list_their_changes_and_nothing_ticked_says_nothing_changes()
    {
        var editor = Opened();

        editor.Show(Preview);

        Assert.Equal([false, true], editor.Choices.Select(choice => choice.IsChecked));
        Assert.Equal([$"{En.SyncAdded} · rules/sql.md"], editor.Changes);
        Assert.True(editor.CanApply);
        editor.Choices[1].ToggleCommand.Execute(null);
        Assert.True(editor.ShowNothing);
        Assert.False(editor.CanApply);
        editor.Choices[0].ToggleCommand.Execute(null);
        Assert.Equal([$"{En.SyncReplaced} · settings.json"], editor.Changes);
        Assert.Equal([Settings], editor.Chosen);
    }

    [Fact]
    public void A_finished_sync_says_what_it_changed_and_where_the_backup_went_and_cannot_run_again()
    {
        var editor = Opened();
        editor.Show(Preview);

        editor.Finish(new SyncReport([Preview.Changes[0]], @"C:\Users\user\data\sync-backups\1"));

        Assert.Equal(Texts.Fill(En.SyncDone, 1, @"C:\Users\user\data\sync-backups\1"), editor.Done);
        Assert.Equal(En.Close, editor.CloseText);
        Assert.False(editor.CanApply);
        Assert.False(editor.ShowNothing);
    }

    [Fact]
    public void A_failed_preview_is_told_and_offers_nothing_to_apply()
    {
        var editor = Opened();

        editor.Fail("That didn't work: no folder");

        Assert.True(editor.HasError);
        Assert.False(editor.CanApply);
        Assert.Equal(En.Cancel, editor.CloseText);
    }

    private static SyncEditor Opened()
    {
        var editor = new SyncEditor(En, () => Task.CompletedTask, () => { });
        editor.Open(En, "From Main (master) into Team", "help");
        return editor;
    }
}
