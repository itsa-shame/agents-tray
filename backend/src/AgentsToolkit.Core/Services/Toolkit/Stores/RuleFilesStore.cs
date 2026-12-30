using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Stores;

/// <summary>
///     An agent's rules kept as a Markdown file each under <paramref name="relativePath" /> of its folder (Claude
///     Code's <c>rules</c>, Antigravity's <c>config/rules</c>): read through the agent's frontmatter
///     (<paramref name="format" />). A rule the folder has is replaced and removed where its file is, a subfolder's
///     included; a new one is written as <c>&lt;name&gt;.md</c> at the top of that folder.
/// </summary>
public sealed class RuleFilesStore(string relativePath, IRuleFileFormat format)
    : PortableStore<PortableRule>(ToolkitKind.Rules)
{
    public override string NativeFormat => format.Name;

    private const string Extension = ".md";

    public override IReadOnlyList<PortableRule> ReadItems(string home)
    {
        return Files(home).Select(file => Read(file.Name, file.Path)).ToList();
    }

    public override bool Has(string home, string name)
    {
        return PathOf(home, name) is not null;
    }

    public override bool HoldsItem(string home, PortableRule item)
    {
        return PathOf(home, item.Name) is { } file && PortableNames.SameText(SharedFile.ReadAllText(file), TextOf(item));
    }

    public override void BackUp(string home, string name, string backupFolder)
    {
        if (PathOf(home, name) is not { } file) return;

        BackUpFile(file, backupFolder, Path.GetRelativePath(Path.GetFullPath(home), file).Replace('\\', '/'));
    }

    public override void WriteItem(string home, PortableRule item)
    {
        SharedFile.WriteAllTextAtomic(PathOf(home, item.Name) ?? FileIn(home, item.Name), TextOf(item));
    }

    public override IReadOnlyList<string> Watched(string home)
    {
        return [RootIn(home)];
    }

    /// <summary>Deletes the rule's file, and the subfolders that leaves empty.</summary>
    public override void Remove(string home, string name)
    {
        if (PathOf(home, name) is not { } file) return;

        File.Delete(file);
        var root = Path.GetFullPath(RootIn(home)).TrimEnd(Path.DirectorySeparatorChar);
        for (var folder = Path.GetDirectoryName(file);
             folder is not null && folder.Length > root.Length && !Directory.EnumerateFileSystemEntries(folder).Any();
             folder = Path.GetDirectoryName(folder))
            Directory.Delete(folder);
    }

    protected override IReadOnlyList<ToolkitNote> NotesFor(PortableRule item)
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

    /// <summary>The rules' files by name, in name order; of two files that give one name the first counts.</summary>
    private List<(string Name, string Path)> Files(string home)
    {
        var root = new DirectoryInfo(RootIn(home));
        if (!root.Exists || root.LinkTarget is not null) return [];

        var files = new List<(string Name, string Path)>();
        Collect(root, "", files);
        return files.OrderBy(file => file.Name, StringComparer.Ordinal)
            .ThenBy(file => file.Path, StringComparer.Ordinal)
            .DistinctBy(file => file.Name)
            .ToList();
    }

    private string? PathOf(string home, string name)
    {
        return Files(home).Find(file => file.Name == name).Path;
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
