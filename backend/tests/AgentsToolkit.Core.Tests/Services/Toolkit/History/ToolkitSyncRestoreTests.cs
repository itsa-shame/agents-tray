using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Tests.Services.Toolkit.History;

/// <summary>
///     Reading the history and putting values back through the sync (docs/toolkit-history/PLAN.md, T5–T9), over
///     scratch folders of the agents.
/// </summary>
public class ToolkitSyncRestoreTests
{
    private const string Review = "---\nname: review\ndescription: Проверяет изменения\n---\n\nПрочитай дифф.\n";

    private const string Deploy = "---\nname: deploy\ndescription: Выкладывает\n---\n\nВыложи.\n";

    [Fact]
    public void A_restored_version_reaches_every_folder()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        var merge = kit.Journal!.Records()[0];
        kit.Write(claude, "skills/review/SKILL.md", Edited(Review, 1));
        kit.Sync.Run([claude, codex]);

        var result = kit.Sync.Restore([claude, codex], merge.Id, Key("skills/review"));

        Assert.Empty(result.Pass.Conflicts);
        Assert.Equal(Review, kit.Read(claude, "skills/review/SKILL.md"));
        Assert.Equal(Review, kit.Read(codex, "skills/review/SKILL.md"));
        var restore = kit.Journal.Records()[0];
        Assert.Equal(ToolkitHistoryCause.Restore, restore.Cause);
        Assert.Empty(Assert.Single(restore.Entries).Origins);
    }

    [Fact]
    public void A_removed_entry_comes_back_and_restoring_a_removal_removes_it_everywhere()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        var merge = kit.Journal!.Records()[0];
        kit.Delete(codex, "skills/review");
        kit.Sync.Run([claude, codex]);
        var removal = kit.Journal.Records()[0];

        kit.Sync.Restore([claude, codex], merge.Id, Key("skills/review"));
        var (claudeBack, codexBack) = (ToolkitKit.Keys(claude), ToolkitKit.Keys(codex));
        kit.Sync.Restore([claude, codex], removal.Id, Key("skills/review"));

        Assert.Equal(["skills/review"], claudeBack);
        Assert.Equal(["skills/review"], codexBack);
        Assert.Empty(ToolkitKit.Keys(claude));
        Assert.Empty(ToolkitKit.Keys(codex));
    }

    [Fact]
    public void A_folder_edited_meanwhile_meets_the_restored_version_as_a_conflict()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        var merge = kit.Journal!.Records()[0];
        kit.Write(claude, "skills/review/SKILL.md", Edited(Review, 1));
        kit.Sync.Run([claude, codex]);
        kit.Write(codex, "skills/review/SKILL.md", Edited(Review, 2));

        var result = kit.Sync.Restore([claude, codex], merge.Id, Key("skills/review"));

        Assert.Equal("skills/review", Assert.Single(result.Pass.Conflicts).Id);
        Assert.Equal(Edited(Review, 2), kit.Read(codex, "skills/review/SKILL.md"));
    }

    [Fact]
    public void An_undo_puts_back_what_the_change_replaced_and_leaves_what_changed_again()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Write(claude, "skills/deploy/SKILL.md", Deploy);
        kit.Sync.Run([claude, codex], merge: true);
        kit.Write(claude, "skills/review/SKILL.md", Edited(Review, 1));
        kit.Write(claude, "skills/deploy/SKILL.md", Edited(Deploy, 1));
        kit.Sync.Run([claude, codex]);
        var both = kit.Journal!.Records()[0];
        kit.Write(codex, "skills/review/SKILL.md", Edited(Review, 2));
        kit.Sync.Run([claude, codex]);

        var detail = kit.Sync.Change(both.Id)!;
        var result = kit.Sync.Undo([claude, codex], both.Id);

        Assert.Equal(2, both.Entries.Count);
        Assert.True(detail.CanUndo);
        Assert.Equal([true, false], detail.Entries.Select(entry => entry.InUndo));
        Assert.Equal(["skills/review"], result.Left.Select(key => key.ToString()));
        Assert.Equal(Deploy, kit.Read(claude, "skills/deploy/SKILL.md"));
        Assert.Equal(Deploy, kit.Read(codex, "skills/deploy/SKILL.md"));
        Assert.Equal(Edited(Review, 2), kit.Read(claude, "skills/review/SKILL.md"));
        Assert.Equal(ToolkitHistoryCause.Undo, kit.Journal.Records()[0].Cause);
    }

    [Fact]
    public void Undoing_an_addition_removes_the_entry_everywhere()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        kit.Write(codex, "skills/deploy/SKILL.md", Deploy);
        kit.Sync.Run([claude, codex]);
        var added = kit.Journal!.Records()[0];

        var result = kit.Sync.Undo([claude, codex], added.Id);

        Assert.Empty(result.Left);
        Assert.Equal(["skills/review"], ToolkitKit.Keys(claude));
        Assert.Equal(["skills/review"], ToolkitKit.Keys(codex));
    }

    [Fact]
    public void Nothing_is_put_back_while_the_toolkit_is_off_and_the_start_cannot_be_undone()
    {
        using var kit = new ToolkitKit(true);
        var claude = kit.Claude("c1");
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude], merge: true);
        kit.Journal!.Clear();
        kit.Sync.StartHistory();
        var started = kit.Journal.Records()[0];

        Assert.Throws<InvalidOperationException>(() => kit.Sync.Undo([claude], started.Id));
        Assert.Throws<KeyNotFoundException>(() => kit.Sync.Restore([claude], "20260101-000000-000-000", Key("skills/review")));
        Assert.Throws<KeyNotFoundException>(() => kit.Sync.Restore([claude], started.Id, Key("rules/style")));
        Assert.False(kit.Sync.Change(started.Id)!.CanUndo);
        kit.Sync.Disable();
        Assert.Throws<InvalidOperationException>(() => kit.Sync.Restore([claude], started.Id, Key("skills/review")));
        Assert.False(Assert.Single(kit.Sync.Change(started.Id)!.Entries).CanRestore);
    }

    [Fact]
    public void A_change_shows_the_diff_of_each_entry()
    {
        using var kit = new ToolkitKit(true);
        var claude = kit.Claude("c1");
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude], merge: true);
        kit.Write(claude, "skills/review/SKILL.md", Edited(Review, 1));
        kit.Sync.Run([claude]);

        var detail = kit.Sync.Change(kit.Journal!.Records()[0].Id)!;

        var entry = Assert.Single(detail.Entries);
        Assert.True(entry.CanRestore);
        var text = Assert.Single(entry.Texts);
        Assert.Equal(("SKILL.md", ToolkitTextKind.File), (text.Name, text.Kind));
        Assert.Contains(text.Hunks.Single().Lines,
            line => line.Kind == ToolkitDiffLineKind.Added && line.Text == "Правка 1.");
        Assert.Null(kit.Sync.Change("20260101-000000-000-000"));
    }

    [Fact]
    public void The_history_comes_in_pages_and_by_entry()
    {
        using var kit = new ToolkitKit(true);
        var claude = kit.Claude("c1");
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude], merge: true);
        kit.Write(claude, "skills/deploy/SKILL.md", Deploy);
        kit.Sync.Run([claude]);
        kit.Write(claude, "skills/review/SKILL.md", Edited(Review, 1));
        kit.Sync.Run([claude]);

        var first = kit.Sync.History(null, 2);
        var second = kit.Sync.History(first.Next, 2);
        var review = kit.Sync.History(null, 10, Key("skills/review"));

        Assert.Equal(2, first.Records.Count);
        Assert.NotNull(first.Next);
        Assert.Equal(ToolkitHistoryCause.Merge, Assert.Single(second.Records).Cause);
        Assert.Null(second.Next);
        Assert.Equal(2, review.Records.Count);
        Assert.Null(review.Next);
    }

    private static string Edited(string text, int number)
    {
        return text + $"\nПравка {number}.\n";
    }

    private static ToolkitKey Key(string text)
    {
        return ToolkitKey.Parse(text);
    }
}
