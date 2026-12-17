using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Core.Services.Toolkit.Models;

namespace AgentsTray.Core.Tests.Services.Toolkit;

/// <summary>Passes of the shared toolkit over scratch folders of the three agents (docs/shared-toolkit/PLAN.md, K2).</summary>
public class ToolkitSyncTests
{
    private const string Review = "---\nname: review\ndescription: Проверяет изменения\n---\n\nПрочитай дифф.\n";

    private const string ClaudeAgent = "---\nname: reviewer\ndescription: Проверяет код, затем тесты\nmodel: opus\n---\n\nПиши кратко.\n";

    private static readonly string[] Everything =
    [
        "agents/reviewer", "rules/api", "rules/style", "servers/docs", "servers/feed", "skills/deploy", "skills/review"
    ];

    [Fact]
    public void The_first_merge_gives_every_folder_every_entry_and_the_next_pass_changes_nothing()
    {
        using var kit = new ToolkitKit();
        var (claude, codex, agy) = (kit.Claude("c1"), kit.Codex("x1"), kit.Agy("a1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Write(claude, "rules/style.md", "Пиши коротко.\n");
        kit.Write(claude, "agents/reviewer.md", ClaudeAgent);
        kit.Write(claude, ".claude.json",
            """{ "mcpServers": { "docs": { "type": "stdio", "command": "npx", "args": ["-y", "docs"] }, "ai-memory": { "command": "x" } } }""");
        kit.Write(codex, "skills/deploy/SKILL.md", "---\nname: deploy\ndescription: Deploys\n---\n\nShip it.\n");
        kit.Write(codex, "config.toml", "model = \"gpt-5.5\"\n\n[mcp_servers.feed]\ncommand = \"uvx\"\nargs = [\"feed\"]\n");
        kit.Write(agy, "config/rules/api.md", "---\ntrigger: glob\nglobs: src/api/**\n---\n\nПроверяй ввод.\n");

        var merge = kit.Sync.Run([claude, codex, agy], merge: true);
        var next = kit.Sync.Run([claude, codex, agy]);

        Assert.True(merge.Done);
        Assert.Empty(merge.Conflicts);
        Assert.Empty(merge.Unread);
        Assert.Equal(Everything, ToolkitKit.Keys(claude));
        Assert.Equal(Everything, ToolkitKit.Keys(codex));
        Assert.Equal(Everything, ToolkitKit.Keys(agy));
        Assert.Equal(["src/api/**"], Assert.IsType<PortableRule>(ToolkitKit.Entry(claude, "rules/api")).Globs);
        Assert.Contains("model = \"gpt-5.5\"", kit.Read(codex, "config.toml"), StringComparison.Ordinal);
        Assert.Contains("ai-memory", kit.Read(claude, ".claude.json"), StringComparison.Ordinal);
        Assert.Equal(0, next.Changed);
        Assert.Empty(next.Conflicts);
    }

    [Fact]
    public void A_merge_with_two_values_of_one_entry_waits_for_a_choice_and_the_replaced_one_is_backed_up()
    {
        using var kit = new ToolkitKit();
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        const string other = "---\nname: review\ndescription: Reviews\n---\n\nRead the diff twice.\n";
        kit.Write(codex, "skills/review/SKILL.md", other);

        var first = kit.Sync.Run([claude, codex], merge: true);
        var filesAfterRefusal = kit.Files.Exists;
        var conflict = Assert.Single(first.Conflicts);
        var codexValue = conflict.Variants.Single(variant => variant.Folders.Contains(codex.Id)).Id;
        var second = kit.Sync.Run([claude, codex], new Dictionary<string, string> { [conflict.Id] = codexValue }, true);

        Assert.False(first.Done);
        Assert.False(filesAfterRefusal);
        Assert.Equal("skills/review", conflict.Id);
        Assert.Equal(2, conflict.Variants.Count);
        Assert.True(second.Done);
        Assert.Equal(other, kit.Read(claude, "skills/review/SKILL.md"));
        var backup = Directory.GetFiles(kit.Backups, "SKILL.md", SearchOption.AllDirectories);
        Assert.Equal(Review, File.ReadAllText(Assert.Single(backup)));
    }

    [Fact]
    public void An_edit_goes_to_every_folder_and_an_agent_keeps_the_settings_only_its_kind_has()
    {
        using var kit = new ToolkitKit();
        var (claude, codex, agy) = (kit.Claude("c1"), kit.Codex("x1"), kit.Agy("a1"));
        kit.Write(claude, "agents/reviewer.md", ClaudeAgent);
        kit.Sync.Run([claude, codex, agy], merge: true);
        var toml = kit.Read(codex, "agents/reviewer.toml");
        kit.Write(codex, "agents/reviewer.toml", "model = \"gpt-5.5\"\n" + toml);

        var ownSetting = kit.Sync.Run([claude, codex, agy]);
        kit.Write(claude, "agents/reviewer.md", ClaudeAgent.Replace("затем тесты", "потом тесты", StringComparison.Ordinal));
        var edit = kit.Sync.Run([claude, codex, agy]);

        Assert.Equal(0, ownSetting.Changed);
        Assert.Equal(2, edit.Changed);
        Assert.Equal("Проверяет код, потом тесты",
            Assert.IsType<PortableAgent>(ToolkitKit.Entry(agy, "agents/reviewer")).Description);
        var codexFile = kit.Read(codex, "agents/reviewer.toml");
        Assert.StartsWith("model = \"gpt-5.5\"\n", codexFile, StringComparison.Ordinal);
        Assert.Contains("потом тесты", codexFile, StringComparison.Ordinal);
        Assert.Contains("model: opus", kit.Read(claude, "agents/reviewer.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_removal_goes_to_every_folder_with_a_backup()
    {
        using var kit = new ToolkitKit();
        var (claude, codex, agy) = (kit.Claude("c1"), kit.Codex("x1"), kit.Agy("a1"));
        kit.Write(agy, "config/rules/api.md", "---\ntrigger: always_on\n---\n\nПроверяй ввод.\n");
        kit.Write(agy, "config/rules/db.md", "---\ntrigger: always_on\n---\n\nТолько миграции.\n");
        kit.Sync.Run([claude, codex, agy], merge: true);

        kit.Delete(agy, "config/rules/api.md");
        var pass = kit.Sync.Run([claude, codex, agy]);

        Assert.Empty(pass.Conflicts);
        Assert.Equal(["rules/db"], ToolkitKit.Keys(claude));
        Assert.Equal(["rules/db"], ToolkitKit.Keys(codex));
        Assert.Contains(Directory.GetFiles(kit.Backups, "*", SearchOption.AllDirectories),
            file => File.ReadAllText(file).Contains("Проверяй ввод.", StringComparison.Ordinal));
    }

    [Fact]
    public void Two_different_edits_of_one_entry_are_a_conflict_that_freezes_it_until_a_value_is_chosen()
    {
        using var kit = new ToolkitKit();
        var (claude, codex, agy) = (kit.Claude("c1"), kit.Codex("x1"), kit.Agy("a1"));
        kit.Write(claude, "rules/style.md", "Пиши коротко.\n");
        kit.Sync.Run([claude, codex, agy], merge: true);
        var codexBefore = kit.Read(codex, "AGENTS.md");

        kit.Write(claude, "rules/style.md", "Пиши очень коротко.\n");
        kit.Write(agy, "config/rules/style.md", "---\ntrigger: always_on\n---\n\nПиши подробно.\n");
        var open = kit.Sync.Run([claude, codex, agy]);
        var codexWhileOpen = kit.Read(codex, "AGENTS.md");
        var conflict = Assert.Single(open.Conflicts);
        var agyValue = conflict.Variants.Single(variant => variant.Folders.Contains(agy.Id)).Id;
        var settled = kit.Sync.Run([claude, codex, agy], new Dictionary<string, string> { [conflict.Id] = agyValue });

        Assert.Equal(0, open.Changed);
        Assert.Equal(codexBefore, codexWhileOpen);
        Assert.Empty(settled.Conflicts);
        Assert.Equal("Пиши подробно.\n", kit.Read(claude, "rules/style.md"));
        Assert.Contains("Пиши подробно.", kit.Read(codex, "AGENTS.md"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ConflictVariant.RestoreId, 6)]
    [InlineData(ConflictVariant.RemovedId, 0)]
    public void A_folder_that_lost_many_entries_at_once_asks_first(string choice, int codexKeeps)
    {
        using var kit = new ToolkitKit();
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        for (var number = 1; number <= 6; number++)
            kit.Write(claude, $"skills/s{number}/SKILL.md", $"---\nname: s{number}\ndescription: Skill {number}\n---\n\nDo {number}.\n");
        kit.Sync.Run([claude, codex], merge: true);

        kit.Delete(claude, "skills");
        var held = kit.Sync.Run([claude, codex]);
        var codexWhileHeld = ToolkitKit.Keys(codex).Count;
        var conflict = Assert.Single(held.Conflicts);
        kit.Sync.Run([claude, codex], new Dictionary<string, string> { [conflict.Id] = choice });

        Assert.Equal(6, codexWhileHeld);
        Assert.Equal(ToolkitConflict.MassRemovalId(claude.Id), conflict.Id);
        Assert.Equal(6, conflict.Keys.Count);
        Assert.Equal(codexKeeps, ToolkitKit.Keys(codex).Count);
        Assert.Equal(codexKeeps, ToolkitKit.Keys(claude).Count);
    }

    [Fact]
    public void A_server_that_would_not_run_there_or_that_the_agent_cannot_have_is_not_written_and_not_asked_again()
    {
        using var kit = new ToolkitKit();
        var (claude, server) = (kit.Claude("c1"), kit.Codex("x1", HostOs.Linux));
        kit.Write(claude, ".claude.json", """
            { "mcpServers": {
                "win": { "type": "stdio", "command": "C:\\Tools\\srv.exe" },
                "events": { "type": "sse", "url": "https://example.com/sse" },
                "docs": { "type": "stdio", "command": "npx", "args": ["docs"] } } }
            """);

        var merge = kit.Sync.Run([claude, server], merge: true);
        var next = kit.Sync.Run([claude, server]);

        var outcomes = merge.Outcomes[server.Id].ToDictionary(outcome => outcome.Key.ToString());
        Assert.Equal(NotHereReason.OtherOs, outcomes["servers/win"].NotHere);
        Assert.Equal(NotHereReason.Unsupported, outcomes["servers/events"].NotHere);
        Assert.Equal(ApplyResult.Written, outcomes["servers/docs"].Result);
        Assert.Equal(["servers/docs"], ToolkitKit.Keys(server));
        Assert.Empty(next.Outcomes);
    }

    [Fact]
    public void A_folder_left_out_of_passes_catches_up_and_its_own_edit_against_a_newer_value_is_a_conflict()
    {
        using var kit = new ToolkitKit();
        var (claude, codex, agy) = (kit.Claude("c1"), kit.Codex("x1"), kit.Agy("a1"));
        kit.Write(claude, "rules/style.md", "Первая версия.\n");
        kit.Sync.Run([claude, codex, agy], merge: true);

        kit.Write(claude, "rules/style.md", "Вторая версия.\n");
        kit.Sync.Run([claude, codex]);
        var caughtUp = kit.Sync.Run([claude, codex, agy]);
        var agyAfterCatchUp = Assert.IsType<PortableRule>(ToolkitKit.Entry(agy, "rules/style")).Body;
        kit.Write(agy, "config/rules/style.md", "---\ntrigger: always_on\n---\n\nПравка без связи.\n");
        kit.Write(claude, "rules/style.md", "Третья версия.\n");
        kit.Sync.Run([claude, codex]);
        var stale = kit.Sync.Run([claude, codex, agy]);

        Assert.Equal(1, caughtUp.Changed);
        Assert.Equal("Вторая версия.\n", agyAfterCatchUp);
        var conflict = Assert.Single(stale.Conflicts);
        Assert.Contains(conflict.Variants, variant => variant.Folders.Contains(ToolkitConflict.Toolkit));
        Assert.Contains(conflict.Variants, variant => variant.Folders.Contains(agy.Id));
    }

    [Fact]
    public void A_subscription_that_joins_brings_what_only_it_has_and_its_other_value_is_a_conflict()
    {
        using var kit = new ToolkitKit();
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "skills/review/SKILL.md", Review);
        kit.Sync.Run([claude, codex], merge: true);
        var joining = kit.Claude("c2");
        kit.Write(joining, "skills/review/SKILL.md", Review.Replace("дифф", "весь дифф", StringComparison.Ordinal));
        kit.Write(joining, "skills/extra/SKILL.md", "---\nname: extra\ndescription: Только здесь\n---\n\nX.\n");

        var preview = kit.Sync.Preview([claude, codex, joining]);
        var conflict = Assert.Single(preview.Plan.Conflicts);
        var keep = conflict.Variants.Single(variant => variant.Folders.Contains(ToolkitConflict.Toolkit)).Id;
        var joined = kit.Sync.Run([claude, codex, joining], new Dictionary<string, string> { [conflict.Id] = keep }, true);

        Assert.True(joined.Done);
        Assert.Equal(Review, kit.Read(joining, "skills/review/SKILL.md"));
        Assert.Equal(["skills/extra", "skills/review"], ToolkitKit.Keys(codex));
    }

    [Fact]
    public void Copies_of_one_agent_in_two_kinds_merge_and_two_texts_of_one_kind_are_a_conflict()
    {
        using var kit = new ToolkitKit();
        var (claude, codex, other) = (kit.Claude("c1"), kit.Codex("x1"), kit.Claude("c2"));
        kit.Write(claude, "agents/reviewer.md", ClaudeAgent);
        kit.Write(codex, "agents/reviewer.toml",
            "name = \"reviewer\"\ndescription = \"Проверяет код, затем тесты\"\nmodel = \"gpt-5.5\"\ndeveloper_instructions = \"Пиши кратко.\"\n");

        var twoKinds = kit.Sync.Preview([claude, codex]);
        kit.Write(other, "agents/reviewer.md", ClaudeAgent.Replace("opus", "sonnet", StringComparison.Ordinal));
        var oneKind = kit.Sync.Preview([claude, codex, other]);

        Assert.Empty(twoKinds.Plan.Conflicts);
        Assert.Empty(twoKinds.Plan.Actions);
        Assert.Equal(2, Assert.Single(oneKind.Plan.Conflicts).Variants.Count);
    }

    [Fact]
    public void Forget_drops_a_folders_marks_and_clear_removes_the_toolkits_files()
    {
        using var kit = new ToolkitKit();
        var (claude, codex) = (kit.Claude("c1"), kit.Codex("x1"));
        kit.Write(claude, "rules/style.md", "Пиши коротко.\n");
        kit.Sync.Run([claude, codex], merge: true);

        kit.Sync.Forget(codex.Id);
        var ledger = kit.Files.Load().Ledger;
        kit.Sync.Clear();

        Assert.False(ledger.ContainsKey(codex.Id));
        Assert.True(ledger.ContainsKey(claude.Id));
        Assert.False(kit.Files.Exists);
        Assert.Equal(["rules/style"], ToolkitKit.Keys(codex));
    }
}
