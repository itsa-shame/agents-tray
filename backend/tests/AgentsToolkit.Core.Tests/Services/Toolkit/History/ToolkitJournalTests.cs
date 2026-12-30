using System.Text;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.History;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Tests.Services.Toolkit.History;

/// <summary>The toolkit's history on disk (docs/toolkit-history/PLAN.md, T1–T4, T10), without passes.</summary>
public class ToolkitJournalTests
{
    private readonly JournalClock _clock = new();

    [Fact]
    public void The_start_records_every_entry_of_the_set_once()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        var set = Set(Rule("стиль", "Пиши коротко."), Skill("ревью", "Прочитай дифф."));

        var started = journal.Start(set);
        var again = journal.Start(set);

        Assert.NotNull(started);
        Assert.Null(again);
        Assert.Equal(ToolkitHistoryCause.Started, started.Cause);
        Assert.Equal(["skills/ревью", "rules/стиль"], started.Entries.Select(entry => entry.Key.ToString()));
        Assert.All(started.Entries, entry => Assert.Equal(ToolkitHistoryChange.Added, entry.Change));
        Assert.False(journal.IsEmpty);
    }

    [Fact]
    public void An_empty_set_starts_nothing_and_a_mark_needs_a_started_history()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);

        Assert.Null(journal.Start(Set()));
        Assert.Null(journal.Mark(ToolkitHistoryCause.Off));
        Assert.True(journal.IsEmpty);
    }

    [Fact]
    public void A_record_holds_what_was_added_changed_and_removed_with_where_it_came_from()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        journal.Start(Set(Rule("стиль", "Пиши коротко."), Rule("старое", "Уйдёт.")));

        var record = journal.Record(ToolkitHistoryCause.Pass,
            Set(Rule("стиль", "Пиши ещё короче.") with { Origin = "local/c1" }, Skill("ревью", "Дифф.") with { Origin = "x1/a" }),
            new Dictionary<ToolkitKey, IReadOnlyList<string>> { [Key("rules/старое")] = ["local/x2"] });

        Assert.NotNull(record);
        Assert.Equal(ToolkitHistoryCause.Pass, record.Cause);
        Assert.Collection(record.Entries,
            entry =>
            {
                Assert.Equal("skills/ревью", entry.Key.ToString());
                Assert.Equal(ToolkitHistoryChange.Added, entry.Change);
                Assert.Null(entry.Before);
                Assert.Equal(["x1/a"], entry.Origins);
            },
            entry =>
            {
                Assert.Equal("rules/старое", entry.Key.ToString());
                Assert.Equal(ToolkitHistoryChange.Removed, entry.Change);
                Assert.Null(entry.After);
                Assert.Equal(["local/x2"], entry.Origins);
            },
            entry =>
            {
                Assert.Equal("rules/стиль", entry.Key.ToString());
                Assert.Equal(ToolkitHistoryChange.Changed, entry.Change);
                Assert.Equal("Пиши коротко.", Assert.IsType<PortableRule>(journal.Value(entry.Before!)!.Item).Body);
                Assert.Equal("Пиши ещё короче.", Assert.IsType<PortableRule>(journal.Value(entry.After!)!.Item).Body);
                Assert.Equal(["local/c1"], entry.Origins);
            });
        Assert.Equal(new FolderLabel("Подписка c1", null), record.Folders["local/c1"]);
        Assert.Equal(3, record.Folders.Count);
    }

    [Fact]
    public void The_same_set_again_is_no_record_and_an_unchanged_value_is_stored_once()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        var style = Rule("стиль", "Пиши коротко.");
        journal.Start(Set(style));

        var same = journal.Record(ToolkitHistoryCause.Pass, Set(style with { Origin = "local/c1" }));
        journal.Record(ToolkitHistoryCause.Pass, Set(style, Rule("api", "Проверяй ввод.")));

        Assert.Null(same);
        Assert.Equal(2, journal.Records().Count);
        Assert.Equal(2, Directory.GetFiles(dir.Combine("history", "values")).Length);
    }

    [Fact]
    public void An_agent_text_added_for_another_format_is_no_change_but_the_next_record_starts_from_it()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        var agent = Agent("reviewer", "Пиши кратко.") with
        {
            Natives = new Dictionary<string, string> { ["claude"] = "---\nname: reviewer\nmodel: opus\n---\nПиши кратко.\n" }
        };
        journal.Start(Set(agent));
        var enriched = agent with
        {
            Natives = new Dictionary<string, string>(agent.Natives) { ["codex"] = "name = \"reviewer\"\n" }
        };

        var added = journal.Record(ToolkitHistoryCause.Pass, Set(enriched));
        var edited = journal.Record(ToolkitHistoryCause.Pass, Set(Agent("reviewer", "Пиши подробно.")));

        Assert.Null(added);
        var entry = Assert.Single(edited!.Entries);
        Assert.Equal(["claude", "codex"], journal.Value(entry.Before!)!.Natives.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_change_of_one_agent_text_alone_is_a_change()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        var agent = Agent("reviewer", "Пиши кратко.") with
        {
            Natives = new Dictionary<string, string> { ["claude"] = "model: opus" }
        };
        journal.Start(Set(agent));

        var record = journal.Record(ToolkitHistoryCause.Pass,
            Set(agent with { Natives = new Dictionary<string, string> { ["claude"] = "model: sonnet" } }));

        Assert.Equal(ToolkitHistoryChange.Changed, Assert.Single(record!.Entries).Change);
    }

    [Fact]
    public void A_record_whose_head_was_not_written_is_not_recorded_twice()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        journal.Start(Set(Rule("стиль", "Пиши коротко.")));
        var head = File.ReadAllText(dir.Combine("history", "head.json"));
        var changed = Set(Rule("стиль", "Пиши ещё короче."));
        journal.Record(ToolkitHistoryCause.Pass, changed);
        File.WriteAllText(dir.Combine("history", "head.json"), head);

        var again = journal.Record(ToolkitHistoryCause.Pass, changed);

        Assert.Null(again);
        Assert.Equal(2, journal.Records().Count);
    }

    [Fact]
    public void Records_come_newest_first_and_stay_in_order_when_the_clock_goes_back()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        journal.Start(Set(Rule("a", "1")));
        _clock.Now -= TimeSpan.FromHours(1);
        journal.Record(ToolkitHistoryCause.Pass, Set(Rule("a", "2")));
        journal.Record(ToolkitHistoryCause.Pass, Set(Rule("a", "3")));

        var records = journal.Records();

        Assert.Equal([ToolkitHistoryCause.Pass, ToolkitHistoryCause.Pass, ToolkitHistoryCause.Started],
            records.Select(record => record.Cause));
        Assert.True(string.CompareOrdinal(records[0].Id, records[1].Id) > 0);
        Assert.True(string.CompareOrdinal(records[1].Id, records[2].Id) > 0);
        Assert.Equal("3", Assert.IsType<PortableRule>(journal.Value(records[0].Entries[0].After!)!.Item).Body);
    }

    [Fact]
    public void A_mark_holds_no_entries_and_keeps_the_head()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        journal.Start(Set(Rule("стиль", "Пиши коротко.")));

        var off = journal.Mark(ToolkitHistoryCause.Off);
        var after = journal.Record(ToolkitHistoryCause.Merge, Set(Rule("стиль", "Пиши коротко.")));

        Assert.Empty(off!.Entries);
        Assert.Equal(ToolkitHistoryCause.Off, off.Cause);
        Assert.Null(after);
    }

    [Fact]
    public void Pruning_removes_old_records_and_the_values_no_record_names()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        journal.Start(Set(Rule("стиль", "1")));
        _clock.Now += TimeSpan.FromDays(1);
        journal.Record(ToolkitHistoryCause.Pass, Set(Rule("стиль", "2")));
        _clock.Now += TimeSpan.FromDays(39);
        var newest = journal.Record(ToolkitHistoryCause.Pass, Set(Rule("стиль", "3")));

        var removed = journal.Prune(_clock.Now);

        Assert.Equal(2, removed);
        Assert.Equal(newest!.Id, Assert.Single(journal.Records()).Id);
        Assert.Equal(2, Directory.GetFiles(dir.Combine("history", "values")).Length);
        Assert.Equal("2", Assert.IsType<PortableRule>(journal.Value(newest.Entries[0].Before!)!.Item).Body);
    }

    [Fact]
    public void A_record_of_today_survives_pruning()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        journal.Start(Set(Rule("стиль", "1")));

        Assert.Equal(0, journal.Prune(_clock.Now + ToolkitJournal.Kept - TimeSpan.FromMinutes(1)));
        Assert.Single(journal.Records());
    }

    [Fact]
    public void A_skill_with_binary_files_and_a_server_come_back_as_they_were()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        var skill = Item(new PortableSkill("ревью", [
            new PortableFile("SKILL.md", Encoding.UTF8.GetBytes("---\nname: ревью\n---\nТекст\n")),
            new PortableFile("bin/tool.dat", [0, 255, 1, 128])
        ]));
        var server = Item(new PortableServer("документы", PortableServerKind.Stdio)
        {
            Command = "npx", Arguments = ["-y", "docs"], Environment = [new("API_KEY", "секрет")]
        });

        var record = journal.Start(Set(skill, server))!;

        var skillBack = Assert.IsType<PortableSkill>(journal.Value(record.Entries[0].After!)!.Item);
        Assert.Equal([0, 255, 1, 128], skillBack.Files.Single(file => file.Path == "bin/tool.dat").Content);
        var serverBack = Assert.IsType<PortableServer>(journal.Value(record.Entries[1].After!)!.Item);
        Assert.Equal("секрет", serverBack.Environment.Single().Value);
    }

    [Fact]
    public void Clearing_forgets_everything_and_a_broken_record_is_reported()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        journal.Start(Set(Rule("стиль", "1")));
        File.WriteAllText(Directory.GetFiles(dir.Combine("history", "records")).Single(), "{ broken");

        Assert.Throws<IOException>(() => journal.Records());
        journal.Clear();

        Assert.True(journal.IsEmpty);
        Assert.Empty(journal.Records());
        Assert.False(Directory.Exists(dir.Combine("history")));
    }

    [Fact]
    public void A_file_that_is_no_record_is_left_alone()
    {
        using var dir = new TempDir();
        var journal = Journal(dir);
        journal.Start(Set(Rule("стиль", "1")));
        File.WriteAllText(dir.Combine("history", "records", "notes.json"), "{}");

        Assert.Single(journal.Records());
        Assert.Equal(1, journal.Prune(_clock.Now + TimeSpan.FromDays(400)));
        Assert.True(File.Exists(dir.Combine("history", "records", "notes.json")));
    }

    private ToolkitJournal Journal(TempDir dir)
    {
        return new ToolkitJournal(dir.Combine("history"), _clock, ToolkitKit.Label);
    }

    private static Dictionary<ToolkitKey, ToolkitItem> Set(params ToolkitItem[] items)
    {
        return items.ToDictionary(item => item.Key);
    }

    private static ToolkitItem Rule(string name, string body)
    {
        return Item(new PortableRule(name, body, []));
    }

    private static ToolkitItem Agent(string name, string instructions)
    {
        return Item(new PortableAgent(name, "Проверяет код", instructions));
    }

    private static ToolkitItem Skill(string name, string body)
    {
        return Item(new PortableSkill(name, [new PortableFile("SKILL.md", Encoding.UTF8.GetBytes(body))]));
    }

    private static ToolkitItem Item(PortableItem item)
    {
        var kind = item switch
        {
            PortableSkill => ToolkitKind.Skills,
            PortableRule => ToolkitKind.Rules,
            PortableAgent => ToolkitKind.Agents,
            _ => ToolkitKind.Servers
        };
        return new ToolkitItem(new ToolkitKey(kind, item.Name), item, ToolkitHashes.Neutral(item));
    }

    private static ToolkitKey Key(string text)
    {
        return ToolkitKey.Parse(text);
    }
}
