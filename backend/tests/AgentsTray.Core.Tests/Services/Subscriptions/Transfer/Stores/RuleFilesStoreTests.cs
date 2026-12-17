using AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;
using AgentsTray.Core.Services.Subscriptions.Transfer.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Core.Services.Subscriptions.Transfer.Stores;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Stores;

/// <summary>Rules kept as a file each: Claude Code's <c>paths</c> and Antigravity's <c>trigger</c>.</summary>
public class RuleFilesStoreTests
{
    private readonly RuleFilesStore _claude = new("rules", new ClaudeRuleFormat());
    private readonly RuleFilesStore _agy = new(Path.Combine("config", "rules"), new AgyRuleFormat());

    [Fact]
    public void Claude_rules_are_read_from_subfolders_with_their_paths()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("rules", "style.md"), "# Style\n\nUse tabs.\n");
        dir.Write(Path.Combine("rules", "frontend", "react.md"), "---\npaths:\n  - \"src/**/*.tsx\"\n---\n\nHooks only.\n");
        dir.Write(Path.Combine("rules", "notes.txt"), "not a rule");

        var rules = _claude.ReadItems(dir.Path);

        Assert.Equal(["frontend-react", "style"], rules.Select(rule => rule.Name));
        Assert.Equal(["src/**/*.tsx"], rules[0].Globs);
        Assert.Equal("Hooks only.\n", rules[0].Body);
        Assert.Empty(rules[1].Globs);
        Assert.Equal("# Style\n\nUse tabs.\n", rules[1].Body);
    }

    [Fact]
    public void A_claude_rule_becomes_an_antigravity_rule_with_a_trigger()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("claude", "rules", "style.md"), "# Style\n\nUse tabs.\n");
        dir.Write(Path.Combine("claude", "rules", "react.md"), "---\npaths:\n  - \"src/**/*.tsx\"\n  - \"*.css\"\n---\n\nHooks only.\n");
        var target = dir.Combine("agy");

        foreach (var rule in _claude.ReadItems(dir.Combine("claude"))) _agy.WriteItem(target, rule);

        Assert.Equal("---\ntrigger: always_on\n---\n\n# Style\n\nUse tabs.\n",
            File.ReadAllText(Path.Combine(target, "config", "rules", "style.md")));
        Assert.Equal("---\ntrigger: glob\nglobs: \"src/**/*.tsx,*.css\"\n---\n\nHooks only.\n",
            File.ReadAllText(Path.Combine(target, "config", "rules", "react.md")));
        var back = _agy.ReadItems(target);
        Assert.Equal(["src/**/*.tsx", "*.css"], back[0].Globs);
        Assert.False(back[0].OnDemand);
    }

    [Fact]
    public void An_antigravity_rule_becomes_a_claude_rule_and_one_on_demand_is_told()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("agy", "config", "rules", "api.md"), "---\ntrigger: glob\nglobs: src/api/**\n---\n\nValidate.\n");
        dir.Write(Path.Combine("agy", "config", "rules", "db.md"),
            "---\ntrigger: model_decision\ndescription: When touching the database\n---\n\nMigrations only.\n");
        var target = dir.Combine("claude");

        var rules = _agy.ReadItems(dir.Combine("agy"));
        var notes = _claude.Notes(target, rules);
        foreach (var rule in rules) _claude.WriteItem(target, rule);

        Assert.Equal("---\npaths:\n  - \"src/api/**\"\n---\n\nValidate.\n",
            File.ReadAllText(Path.Combine(target, "rules", "api.md")));
        Assert.Equal("Migrations only.\n", File.ReadAllText(Path.Combine(target, "rules", "db.md")));
        Assert.Empty(notes[0]);
        Assert.Equal([new TransferNote(TransferNoteKind.ScopeLost)], notes[1]);
    }

    [Fact]
    public void A_rule_of_the_same_agent_is_written_as_it_was()
    {
        using var dir = new TempDir();
        var text = "---\ntrigger: model_decision\ndescription: When touching the database\n---\n\nMigrations only.\n";
        dir.Write(Path.Combine("one", "config", "rules", "db.md"), text);
        var rule = Assert.Single(_agy.ReadItems(dir.Combine("one")));

        Assert.False(_agy.HoldsItem(dir.Combine("two"), rule));
        _agy.WriteItem(dir.Combine("two"), rule);

        Assert.Equal(text, File.ReadAllText(dir.Combine("two", "config", "rules", "db.md")));
        Assert.True(_agy.HoldsItem(dir.Combine("two"), rule));
    }

    [Fact]
    public void A_rule_longer_than_antigravity_reads_is_told()
    {
        var rule = new PortableRule("long", new string('x', AgyRuleFormat.MaxBytes), []);

        Assert.Equal([new TransferNote(TransferNoteKind.TooLarge, "24000")], _agy.Notes("", [rule])[0]);
        Assert.Empty(_claude.Notes("", [rule])[0]);
    }

    [Fact]
    public void A_replaced_rule_is_backed_up_under_its_path()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("config", "rules", "style.md"), "old");
        var backup = dir.Combine("backup");

        _agy.BackUp(dir.Path, "style", backup);
        _agy.BackUp(dir.Path, "absent", backup);

        Assert.Equal("old", File.ReadAllText(Path.Combine(backup, "config", "rules", "style.md")));
        Assert.Single(Directory.GetFiles(backup, "*", SearchOption.AllDirectories));
    }
}
