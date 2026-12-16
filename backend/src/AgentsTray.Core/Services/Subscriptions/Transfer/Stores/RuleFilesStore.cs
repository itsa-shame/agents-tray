using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Helpers;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Stores;

/// <summary>
///     An agent's rules kept as a Markdown file each under <paramref name="relativePath" /> of its folder (Claude
///     Code's <c>rules</c>, Antigravity's <c>config/rules</c>): read through the agent's frontmatter
///     (<paramref name="format" />) and written as <c>&lt;name&gt;.md</c> at the top of that folder.
/// </summary>
public sealed class RuleFilesStore(string relativePath, IRuleFileFormat format)
    : PortableStore<PortableRule>(TransferKind.Rules)
{
    private const string Extension = ".md";

    public override IReadOnlyList<PortableRule> ReadItems(string home)
    {
        var root = new DirectoryInfo(RootIn(home));
        if (!root.Exists || root.LinkTarget is not null) return [];

        var files = new List<(string Name, string Path)>();
        Collect(root, "", files);
        return files.OrderBy(file => file.Name, StringComparer.Ordinal)
            .DistinctBy(file => file.Name)
            .Select(file => Read(file.Name, file.Path))
            .ToList();
    }

    public override bool Has(string home, string name)
    {
        return File.Exists(FileIn(home, name));
    }

    public override bool HoldsItem(string home, PortableRule item)
    {
        var file = FileIn(home, item.Name);
        return File.Exists(file) && PortableNames.SameText(SharedFile.ReadAllText(file), TextOf(item));
    }

    public override void BackUp(string home, string name, string backupFolder)
    {
        BackUpFile(FileIn(home, name), backupFolder, $"{relativePath.Replace('\\', '/')}/{PortableNames.FileName(name)}{Extension}");
    }

    public override void WriteItem(string home, PortableRule item)
    {
        SharedFile.WriteAllTextAtomic(FileIn(home, item.Name), TextOf(item));
    }

    protected override IReadOnlyList<TransferNote> NotesFor(PortableRule item)
    {
        return item.NativeIn(format.Name) is null ? format.Notes(item, TextOf(item)) : [];
    }

    private PortableRule Read(string name, string path)
    {
        var text = SharedFile.ReadAllText(path);
        return format.Parse(name, text) with { Native = new PortableNative(format.Name, text) };
    }

    /// <summary>The rule's own text where it came from this format, so nothing of it is lost; else composed.</summary>
    private string TextOf(PortableRule item)
    {
        return item.NativeIn(format.Name) ?? format.Compose(item);
    }

    private void Collect(DirectoryInfo folder, string prefix, List<(string Name, string Path)> files)
    {
        foreach (var entry in folder.EnumerateFileSystemInfos().Where(entry => entry.LinkTarget is null))
            switch (entry)
            {
                case FileInfo file when file.Extension.Equals(Extension, StringComparison.OrdinalIgnoreCase):
                    files.Add((prefix + Path.GetFileNameWithoutExtension(file.Name), file.FullName));
                    break;
                case DirectoryInfo child when format.Recursive:
                    Collect(child, $"{prefix}{child.Name}-", files);
                    break;
            }
    }

    private string RootIn(string home)
    {
        return Path.Combine(home, relativePath);
    }

    private string FileIn(string home, string name)
    {
        return Path.Combine(RootIn(home), PortableNames.FileName(name) + Extension);
    }
}
