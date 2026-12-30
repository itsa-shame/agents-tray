using System.Globalization;
using System.Text;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Codex;

/// <summary>
///     Codex's rules: the block of its <c>AGENTS.md</c> (<see cref="CodexRulesBlock" />). Its <c>rules/</c> folder is
///     its command approval policy, not this. Codex reads 32 KiB of the instructions (<c>project_doc_max_bytes</c>),
///     so the notes tell from which rule on the file would be longer than that.
/// </summary>
public sealed class CodexRulesStore : PortableStore<PortableRule>
{
    public const string FileName = "AGENTS.md";

    /// <summary>What Codex reads of its instructions by default, in bytes.</summary>
    public const int MaxBytes = 32 * 1024;

    public CodexRulesStore() : base(ToolkitKind.Rules)
    {
    }

    public override IReadOnlyList<PortableRule> ReadItems(string home)
    {
        return CodexRulesBlock.Read(TextOf(home));
    }

    public override bool Has(string home, string name)
    {
        return ReadItems(home).Any(rule => rule.Name == name);
    }

    public override bool HoldsItem(string home, PortableRule item)
    {
        return CodexRulesBlock.Holds(TextOf(home), item);
    }

    public override void BackUp(string home, string name, string backupFolder)
    {
        BackUpFile(FileIn(home), backupFolder, FileName);
    }

    public override void WriteItem(string home, PortableRule item)
    {
        SharedFile.WriteAllTextAtomic(FileIn(home), CodexRulesBlock.With(TextOf(home), item));
    }

    public override IReadOnlyList<string> Watched(string home)
    {
        return [FileIn(home)];
    }

    public override void Remove(string home, string name)
    {
        if (TextOf(home) is not { } text || !Has(home, name)) return;

        SharedFile.WriteAllTextAtomic(FileIn(home), CodexRulesBlock.Without(text, name));
    }

    /// <summary>The rules are added one after another to the file as it is: each learns whether it still fits.</summary>
    protected override IReadOnlyList<IReadOnlyList<ToolkitNote>> NotesFor(string home, IReadOnlyList<PortableRule> items)
    {
        var text = TextOf(home);
        var notes = new List<IReadOnlyList<ToolkitNote>>();
        foreach (var item in items)
        {
            text = CodexRulesBlock.With(text, item);
            var own = new List<ToolkitNote>();
            if (item.Globs.Count > 0 || item.OnDemand) own.Add(new ToolkitNote(ToolkitNoteKind.ScopeLost));
            if (Encoding.UTF8.GetByteCount(text) > MaxBytes)
                own.Add(new ToolkitNote(ToolkitNoteKind.TooLarge, MaxBytes.ToString(CultureInfo.InvariantCulture)));
            notes.Add(own);
        }

        return notes;
    }

    private static string FileIn(string home)
    {
        return Path.Combine(home, FileName);
    }

    private static string? TextOf(string home)
    {
        var file = FileIn(home);
        return File.Exists(file) ? SharedFile.ReadAllText(file) : null;
    }
}
