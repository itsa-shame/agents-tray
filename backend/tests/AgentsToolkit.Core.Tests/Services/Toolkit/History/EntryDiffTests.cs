using System.Text;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Tests.Services.Toolkit.History;

/// <summary>An entry's diff between two of its values (docs/toolkit-history/PLAN.md, T7, T8).</summary>
public class EntryDiffTests
{
    private const string Secret = "sk-секретный-токен-123";

    [Fact]
    public void A_rule_whose_body_changed_shows_only_its_body()
    {
        var diff = Assert.Single(EntryDiff.Of(Rule("Пиши коротко.\n"), Rule("Пиши ещё короче.\n")));

        Assert.Equal(ToolkitTextKind.Body, diff.Kind);
        Assert.Equal(ToolkitHistoryChange.Changed, diff.Change);
        Assert.Equal(["Пиши коротко.", "Пиши ещё короче."], diff.Hunks.Single().Lines.Select(line => line.Text));
    }

    [Fact]
    public void A_new_entry_shows_every_part_as_added()
    {
        var diffs = EntryDiff.Of(null, Rule("Пиши коротко.\n") with
        {
            Natives = new Dictionary<string, string> { ["claude"] = "---\nglobs: src/**\n---\nПиши коротко.\n" }
        });

        Assert.Equal([ToolkitTextKind.Body, ToolkitTextKind.Settings, ToolkitTextKind.Native], diffs.Select(diff => diff.Kind));
        Assert.All(diffs, diff => Assert.Equal(ToolkitHistoryChange.Added, diff.Change));
        Assert.Equal("claude", diffs[2].Name);
    }

    [Fact]
    public void A_server_shows_which_variable_changed_and_never_its_value()
    {
        var before = Server(Secret, "{ \"env\": { \"API_KEY\": \"" + Secret + "\" } }");
        var after = Server(Secret + "-новый", "{ \"env\": { \"API_KEY\": \"" + Secret + "-новый\" } }");

        var diffs = EntryDiff.Of(before, after);

        var settings = diffs.Single(diff => diff.Kind == ToolkitTextKind.Settings);
        var lines = settings.Hunks.SelectMany(hunk => hunk.Lines).ToList();
        Assert.Contains(lines, line => line.Kind == ToolkitDiffLineKind.Removed && line.Text.StartsWith("  API_KEY: ••••",
            StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Kind == ToolkitDiffLineKind.Added && line.Text.StartsWith("  API_KEY: ••••",
            StringComparison.Ordinal));
        var hidden = diffs.Single(diff => diff.Kind == ToolkitTextKind.HiddenNative);
        Assert.Equal("claude", hidden.Name);
        var everything = string.Join('\n', diffs.SelectMany(diff => diff.Hunks).SelectMany(hunk => hunk.Lines)
            .Select(line => line.Text));
        Assert.DoesNotContain("секретный", everything, StringComparison.Ordinal);
    }

    [Fact]
    public void A_skill_tells_a_binary_file_by_its_sizes_and_a_new_text_file_by_its_lines()
    {
        var before = Skill(new PortableFile("SKILL.md", Encoding.UTF8.GetBytes("Текст\n")),
            new PortableFile("tool.bin", [0, 1, 2]));
        var after = Skill(new PortableFile("SKILL.md", Encoding.UTF8.GetBytes("Текст\n")),
            new PortableFile("tool.bin", [0, 1, 2, 3, 4]), new PortableFile("notes.md", Encoding.UTF8.GetBytes("Заметка\n")));

        var diffs = EntryDiff.Of(before, after);

        Assert.Equal(["notes.md", "tool.bin"], diffs.Select(diff => diff.Name));
        Assert.Equal(ToolkitHistoryChange.Added, diffs[0].Change);
        Assert.True(diffs[1].Binary);
        Assert.Equal((3L, 5L), (diffs[1].OldSize, diffs[1].NewSize));
    }

    [Fact]
    public void A_file_that_is_no_valid_text_counts_as_binary()
    {
        var diff = Assert.Single(EntryDiff.Of(Skill(new PortableFile("a.dat", [0xC3, 0x28])),
            Skill(new PortableFile("a.dat", [0xC3, 0x29]))));

        Assert.True(diff.Binary);
    }

    [Fact]
    public void A_change_of_line_endings_alone_is_told_so()
    {
        var diff = Assert.Single(EntryDiff.Of(Rule("Один\r\nДва\r\n"), Rule("Один\nДва\n")));

        Assert.True(diff.OnlyLineEndings);
        Assert.Empty(diff.Hunks);
    }

    [Fact]
    public void The_same_value_has_no_diff()
    {
        Assert.Empty(EntryDiff.Of(Rule("Пиши коротко.\n"), Rule("Пиши коротко.\n")));
    }

    private static ToolkitItem Rule(string body)
    {
        var rule = new PortableRule("стиль", body, ["src/**"]);
        return new ToolkitItem(new ToolkitKey(ToolkitKind.Rules, rule.Name), rule, ToolkitHashes.Neutral(rule));
    }

    private static ToolkitItem Server(string key, string native)
    {
        var server = new PortableServer("документы", PortableServerKind.Stdio)
        {
            Command = "npx", Arguments = ["-y", "docs"], Environment = [new("API_KEY", key)]
        };
        return new ToolkitItem(new ToolkitKey(ToolkitKind.Servers, server.Name), server, ToolkitHashes.Neutral(server))
        {
            Natives = new Dictionary<string, string> { ["claude"] = native }
        };
    }

    private static ToolkitItem Skill(params PortableFile[] files)
    {
        var skill = new PortableSkill("ревью", files);
        return new ToolkitItem(new ToolkitKey(ToolkitKind.Skills, skill.Name), skill, ToolkitHashes.Neutral(skill));
    }
}
