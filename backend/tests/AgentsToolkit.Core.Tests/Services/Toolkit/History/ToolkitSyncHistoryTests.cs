using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Tests.Services.Toolkit.History;

/// <summary>
///     Passes of the shared toolkit with its history (docs/toolkit-history/PLAN.md, T3, T4, H-U3), over scratch folders
///     of the agents.
/// </summary>
public class ToolkitSyncHistoryTests
{
    private const string Review = "---\nname: review\ndescription: Проверяет изменения\n---\n\nПрочитай дифф.\n";

    private const string ReviewTwice = "---\nname: review\ndescription: Проверяет изменения\n---\n\nПрочитай дифф дважды.\n";

    [Fact]
    public void A_merge_and_an_edit_are_two_records_and_a_pass_that_changes_nothing_is_none()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        kit.Write(codex, "skills/review/SKILL.md", ReviewTwice);

        kit.Sync.Run([claude, codex]);
        kit.Sync.Run([claude, codex]);

        var records = kit.Journal!.Records();
        Assert.Equal([ToolkitHistoryCause.Pass, ToolkitHistoryCause.Merge], records.Select(record => record.Cause));
        var edit = Assert.Single(records[0].Entries);
        Assert.Equal(ToolkitHistoryChange.Changed, edit.Change);
        Assert.Equal(["local/x1"], edit.Origins);
        Assert.Equal("Подписка x1", records[0].Folders["local/x1"].Subscription);
        Assert.Equal(["local/c1"], Assert.Single(records[1].Entries).Origins);
    }

    [Fact]
    public void An_agent_carried_into_another_kind_makes_no_record_of_its_own()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex, agy) = (kit.Claude("c1"), kit.Codex("x1"), kit.Agy("a1"));
        kit.Write(claude, "agents/reviewer.md",
            "---\nname: reviewer\ndescription: Проверяет код\nmodel: opus\n---\n\nПиши кратко.\n");
        kit.Write(claude, ".claude.json", """{ "mcpServers": { "docs": { "type": "stdio", "command": "npx" } } }""");

        kit.Sync.Run([claude, codex, agy], merge: true);
        kit.Sync.Run([claude, codex, agy]);
        kit.Sync.Run([claude, codex, agy]);

        Assert.Equal(ToolkitHistoryCause.Merge, Assert.Single(kit.Journal!.Records()).Cause);
    }

    [Fact]
    public void A_removal_names_the_folder_it_came_from()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        kit.Delete(codex, "skills/review");

        kit.Sync.Run([claude, codex]);

        var entry = Assert.Single(kit.Journal!.Records()[0].Entries);
        Assert.Equal(ToolkitHistoryChange.Removed, entry.Change);
        Assert.Equal(["local/x1"], entry.Origins);
        Assert.Equal(Review, kit.Journal.Value(entry.Before!) is { Item: PortableSkill skill }
            ? System.Text.Encoding.UTF8.GetString(skill.Files.Single().Content)
            : null);
    }

    [Fact]
    public void A_settled_conflict_is_recorded_as_resolved()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        kit.Write(claude, "skills/review/SKILL.md", ReviewTwice);
        kit.Write(codex, "skills/review/SKILL.md", "---\nname: review\ndescription: Reviews\n---\n\nRead it.\n");

        var open = kit.Sync.Run([claude, codex]);
        var recordsWhileOpen = kit.Journal!.Records().Count;
        var conflict = Assert.Single(open.Conflicts);
        var claudeValue = conflict.Variants.Single(variant => variant.Folders.Contains(claude.Id)).Id;
        kit.Sync.Run([claude, codex], new Dictionary<string, string> { [conflict.Id] = claudeValue });

        Assert.Equal(1, recordsWhileOpen);
        var resolved = kit.Journal.Records()[0];
        Assert.Equal(ToolkitHistoryCause.Resolve, resolved.Cause);
        Assert.Equal(["local/c1"], Assert.Single(resolved.Entries).Origins);
    }

    [Fact]
    public void Turning_off_is_a_record_and_the_next_merge_shows_only_what_changed_meanwhile()
    {
        using var kit = new ToolkitKit(true);
        var claude = kit.Claude("c1");
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Write(claude, "rules/style.md", "Пиши коротко.\n");
        kit.Sync.Run([claude], merge: true);

        kit.Sync.Disable();
        var setAfterOff = kit.Files.Exists;
        kit.Write(claude, "rules/style.md", "Пиши ещё короче.\n");
        kit.Sync.Clear();
        kit.Sync.Run([claude], merge: true);

        Assert.False(setAfterOff);
        var records = kit.Journal!.Records();
        Assert.Equal([ToolkitHistoryCause.Merge, ToolkitHistoryCause.Off, ToolkitHistoryCause.Merge],
            records.Select(record => record.Cause));
        var entry = Assert.Single(records[0].Entries);
        Assert.Equal("rules/style", entry.Key.ToString());
        Assert.Equal(ToolkitHistoryChange.Changed, entry.Change);
    }

    [Fact]
    public void A_set_older_than_the_history_is_recorded_as_started_before_the_first_change()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        kit.Journal!.Clear();
        kit.Write(claude, "skills/review/SKILL.md", ReviewTwice);

        kit.Sync.Run([claude, codex]);

        var records = kit.Journal.Records();
        Assert.Equal([ToolkitHistoryCause.Pass, ToolkitHistoryCause.Started], records.Select(record => record.Cause));
        Assert.Equal(records[1].Entries.Single().After, records[0].Entries.Single().Before);
    }

    [Fact]
    public void Starting_and_clearing_the_history_record_the_present_set()
    {
        using var kit = new ToolkitKit(true);
        var claude = kit.Claude("c1");
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude], merge: true);
        kit.Journal!.Clear();

        kit.Sync.StartHistory();
        kit.Sync.StartHistory();
        var started = kit.Journal.Records();
        kit.Write(claude, "skills/review/SKILL.md", ReviewTwice);
        kit.Sync.Run([claude]);
        kit.Sync.ClearHistory();

        Assert.Equal(ToolkitHistoryCause.Started, Assert.Single(started).Cause);
        var cleared = Assert.Single(kit.Journal.Records());
        Assert.Equal(ToolkitHistoryCause.Started, cleared.Cause);
        Assert.Equal("skills/review", Assert.Single(cleared.Entries).Key.ToString());
    }

    [Fact]
    public void A_history_that_cannot_be_written_stops_no_pass()
    {
        using var kit = new ToolkitKit(true);
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        Directory.CreateDirectory(Path.GetDirectoryName(kit.HistoryRoot)!);
        File.WriteAllText(kit.HistoryRoot, "a file where the history's folder goes");

        var merge = kit.Sync.Run([claude, codex], merge: true);

        Assert.True(merge.Done);
        Assert.Equal(Review, kit.Read(codex, "skills/review/SKILL.md"));
    }
}
