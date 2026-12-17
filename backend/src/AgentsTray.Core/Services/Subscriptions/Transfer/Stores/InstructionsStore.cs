using System.Globalization;
using System.Text;
using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;
using AgentsTray.Core.Services.Subscriptions.Transfer.Helpers;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Stores;

/// <summary>
///     An agent's instructions for every project: one Markdown file of its folder (<c>CLAUDE.md</c>, <c>AGENTS.md</c>,
///     <c>GEMINI.md</c>), carried as the text a person wrote. The blocks a program keeps in the file
///     (<paramref name="blocks" />: a server's notes, Codex's copied rules) are neither read nor replaced: they stay
///     where they are, after the text written.
/// </summary>
/// <param name="maxBytes">What the agent reads of the file, when it has a limit.</param>
public sealed class InstructionsStore(string fileName, IReadOnlyList<MarkedBlock> blocks, int? maxBytes = null)
    : PortableStore<PortableText>(TransferKind.Instructions)
{
    public override IReadOnlyList<PortableText> ReadItems(string home)
    {
        return OwnText(home) is { Length: > 0 } text ? [new PortableText(text)] : [];
    }

    public override bool Has(string home, string name)
    {
        return OwnText(home) is { Length: > 0 };
    }

    public override bool HoldsItem(string home, PortableText item)
    {
        return OwnText(home) is { } text && PortableNames.SameText(text, item.Text);
    }

    public override void BackUp(string home, string name, string backupFolder)
    {
        BackUpFile(FileIn(home), backupFolder, fileName);
    }

    public override void WriteItem(string home, PortableText item)
    {
        SharedFile.WriteAllTextAtomic(FileIn(home), Composed(home, item));
    }

    /// <summary>The instructions are never taken out: a folder has them whatever it holds.</summary>
    /// <exception cref="NotSupportedException">Always.</exception>
    public override void Remove(string home, string name)
    {
        throw new NotSupportedException("The instructions are not removed.");
    }

    protected override IReadOnlyList<IReadOnlyList<TransferNote>> NotesFor(string home, IReadOnlyList<PortableText> items)
    {
        return items.Select(IReadOnlyList<TransferNote> (PortableText item) =>
                maxBytes is { } limit && Encoding.UTF8.GetByteCount(Composed(home, item)) > limit
                    ? [new TransferNote(TransferNoteKind.TooLarge, limit.ToString(CultureInfo.InvariantCulture))]
                    : [])
            .ToList();
    }

    /// <summary>The item's text, then every block the file has, an empty line before each.</summary>
    private string Composed(string home, PortableText item)
    {
        var existing = TextOf(home)?.Replace("\r\n", "\n") ?? "";
        var text = PortableNames.Normalized(item.Text) + "\n";
        foreach (var block in blocks)
            if (block.Inner(existing) is { } inner)
                text = block.With(text, inner);

        return text;
    }

    /// <summary>The file's text without the blocks; null without a file.</summary>
    private string? OwnText(string home)
    {
        if (TextOf(home) is not { } text) return null;

        text = text.Replace("\r\n", "\n");
        foreach (var block in blocks) text = block.Without(text);
        return text.Trim().Length == 0 ? "" : PortableNames.Normalized(text) + "\n";
    }

    private string FileIn(string home)
    {
        return Path.Combine(home, fileName);
    }

    private string? TextOf(string home)
    {
        var file = FileIn(home);
        return File.Exists(file) ? SharedFile.ReadAllText(file) : null;
    }
}
