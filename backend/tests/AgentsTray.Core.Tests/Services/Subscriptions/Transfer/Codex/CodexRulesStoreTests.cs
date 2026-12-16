using AgentsTray.Core.Services.Subscriptions.Transfer.Codex;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Codex;

/// <summary>Codex's rules: a block in AGENTS.md, a part per rule.</summary>
public class CodexRulesStoreTests
{
    private readonly CodexRulesStore _store = new();

    [Fact]
    public void A_rule_goes_into_a_block_after_the_person_s_text()
    {
        using var dir = new TempDir();
        dir.Write("AGENTS.md", "# Mine\n\nBe brief.\n");

        _store.WriteItem(dir.Path, new PortableRule("style", "# Style\n\nUse tabs.\n", []));
        _store.WriteItem(dir.Path, new PortableRule("api", "Validate input.\n", ["src/api/**/*.ts", "*.proto"]));

        Assert.Equal(
            """
            # Mine

            Be brief.

            <!-- rules block: begin -->
            ## Rules

            <!-- rule: style -->
            ### style

            # Style

            Use tabs.
            <!-- /rule -->

            <!-- rule: api -->
            ### api

            Applies to files matching: `src/api/**/*.ts`, `*.proto`

            Validate input.
            <!-- /rule -->
            <!-- rules block: end -->

            """.Replace("\r\n", "\n"),
            File.ReadAllText(dir.Combine("AGENTS.md")));
    }

    [Fact]
    public void Rules_read_back_with_their_files()
    {
        using var dir = new TempDir();
        var style = new PortableRule("style", "# Style\n\nUse tabs.\n", []);
        var api = new PortableRule("api", "Validate input.\n", ["src/api/**/*.ts", "*.proto"]);
        _store.WriteItem(dir.Path, style);
        _store.WriteItem(dir.Path, api);

        var rules = _store.ReadItems(dir.Path);

        Assert.Equal(["style", "api"], rules.Select(rule => rule.Name));
        Assert.Equal("# Style\n\nUse tabs.\n", rules[0].Body);
        Assert.Empty(rules[0].Globs);
        Assert.Equal("Validate input.\n", rules[1].Body);
        Assert.Equal(["src/api/**/*.ts", "*.proto"], rules[1].Globs);
        Assert.True(_store.HoldsItem(dir.Path, style));
        Assert.True(_store.HoldsItem(dir.Path, api));
        Assert.True(_store.Has(dir.Path, "api"));
        Assert.False(_store.Has(dir.Path, "other"));
    }

    [Fact]
    public void A_rule_of_the_same_name_is_replaced_in_place_and_the_rest_stays()
    {
        using var dir = new TempDir();
        dir.Write("AGENTS.md", "# Mine\r\n");
        _store.WriteItem(dir.Path, new PortableRule("style", "Use tabs.\n", []));
        _store.WriteItem(dir.Path, new PortableRule("api", "Validate input.\n", []));
        File.AppendAllText(dir.Combine("AGENTS.md"), "\r\nAfter the block.\r\n");
        var backup = dir.Combine("backup");

        var changed = new PortableRule("style", "Use spaces.\n", []);
        Assert.False(_store.HoldsItem(dir.Path, changed));
        _store.BackUp(dir.Path, "style", backup);
        _store.WriteItem(dir.Path, changed);

        var text = File.ReadAllText(dir.Combine("AGENTS.md"));
        Assert.StartsWith("# Mine\r\n\r\n<!-- rules block: begin -->\r\n", text);
        Assert.EndsWith("<!-- rules block: end -->\r\n\r\nAfter the block.\r\n", text);
        Assert.Equal(["style", "api"], _store.ReadItems(dir.Path).Select(rule => rule.Name));
        Assert.Equal("Use spaces.\n", _store.ReadItems(dir.Path)[0].Body);
        Assert.Contains("Use tabs.", File.ReadAllText(Path.Combine(backup, "AGENTS.md")));
    }

    [Fact]
    public void The_notes_tell_a_lost_scope_and_from_which_rule_on_the_file_is_too_long()
    {
        using var dir = new TempDir();
        dir.Write("AGENTS.md", new string('x', CodexRulesStore.MaxBytes - 600) + "\n");
        var small = new PortableRule("small", "Short.\n", []);
        var scoped = new PortableRule("scoped", "Short.\n", ["*.ts"]);
        var onDemand = new PortableRule("on-demand", new string('y', 600) + "\n", []) { OnDemand = true };
        var last = new PortableRule("last", "Short.\n", []);

        var notes = _store.Notes(dir.Path, [small, scoped, onDemand, last]);

        Assert.Empty(notes[0]);
        Assert.Equal([new TransferNote(TransferNoteKind.ScopeLost)], notes[1]);
        Assert.Equal(
            [new TransferNote(TransferNoteKind.ScopeLost), new TransferNote(TransferNoteKind.TooLarge, "32768")],
            notes[2]);
        Assert.Equal([new TransferNote(TransferNoteKind.TooLarge, "32768")], notes[3]);
    }

    [Fact]
    public void No_file_has_no_rules()
    {
        using var dir = new TempDir();

        Assert.Empty(_store.ReadItems(dir.Path));
        Assert.False(_store.HoldsItem(dir.Path, new PortableRule("x", "y", [])));
    }
}
