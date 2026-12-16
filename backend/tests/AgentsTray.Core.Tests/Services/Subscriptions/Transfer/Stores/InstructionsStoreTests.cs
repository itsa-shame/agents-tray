using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Core.Services.Subscriptions.Transfer.Stores;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Stores;

/// <summary>The instructions as the text a person wrote; a program's blocks stay where they are.</summary>
public class InstructionsStoreTests
{
    private static readonly MarkedBlock Block = new("<!-- begin -->", "<!-- end -->");

    private readonly InstructionsStore _store = new("AGENTS.md", [Block], 200);

    [Fact]
    public void The_text_is_read_without_the_blocks()
    {
        using var dir = new TempDir();
        dir.Write("AGENTS.md", "# Mine\r\n\r\nBe brief.\r\n\r\n<!-- begin -->\r\nkept by a program\r\n<!-- end -->\r\n");

        Assert.Equal("# Mine\n\nBe brief.\n", Assert.Single(_store.ReadItems(dir.Path)).Text);
        Assert.True(_store.Has(dir.Path, ""));
    }

    [Fact]
    public void A_file_with_blocks_alone_or_no_file_has_no_instructions()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("blocks", "AGENTS.md"), "<!-- begin -->\nkept\n<!-- end -->\n");

        Assert.Empty(_store.ReadItems(dir.Combine("blocks")));
        Assert.False(_store.Has(dir.Combine("blocks"), ""));
        Assert.Empty(_store.ReadItems(dir.Combine("none")));
        Assert.False(_store.HoldsItem(dir.Combine("none"), new PortableText("x")));
    }

    [Fact]
    public void The_text_written_replaces_the_person_s_and_keeps_the_blocks()
    {
        using var dir = new TempDir();
        dir.Write("AGENTS.md", "Old text.\n\n<!-- begin -->\nkept by a program\n<!-- end -->\n");
        var item = new PortableText("New text.\n");
        var backup = dir.Combine("backup");

        Assert.False(_store.HoldsItem(dir.Path, item));
        _store.BackUp(dir.Path, "", backup);
        _store.WriteItem(dir.Path, item);

        Assert.Equal("New text.\n\n<!-- begin -->\nkept by a program\n<!-- end -->\n",
            File.ReadAllText(dir.Combine("AGENTS.md")));
        Assert.True(_store.HoldsItem(dir.Path, item));
        Assert.StartsWith("Old text.", File.ReadAllText(Path.Combine(backup, "AGENTS.md")));
    }

    [Fact]
    public void A_text_longer_than_the_agent_reads_is_told()
    {
        using var dir = new TempDir();

        var notes = _store.Notes(dir.Path, [new PortableText("short\n"), new PortableText(new string('x', 201))]);

        Assert.Empty(notes[0]);
        Assert.Equal([new TransferNote(TransferNoteKind.TooLarge, "200")], notes[1]);
    }
}
