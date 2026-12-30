using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Formats;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Stores;

/// <summary>
///     An agent's skills: the folders with a <c>SKILL.md</c> under <paramref name="relativePath" /> of its folder, each
///     carried whole and unchanged (docs/shared-memory/PLAN.md, T3). A skill written replaces the folder of its name:
///     a file the new one lacks goes. The notes name what the agent will not honour of a skill made for another.
/// </summary>
/// <param name="relativePath">Claude Code and Codex: <c>skills</c>; Antigravity: <c>config/skills</c>.</param>
/// <param name="traits">What the agent honours beyond the common format.</param>
/// <param name="skips">Skill folders to leave alone (a skill synced from claude.ai, <c>.trash</c>, <c>.system</c>).</param>
public sealed class SkillFolderStore(string relativePath, SkillTraits traits, Func<DirectoryInfo, bool>? skips = null)
    : PortableStore<PortableSkill>(ToolkitKind.Skills)
{
    /// <summary>The frontmatter fields of the Agent Skills format: any other is some agent's own.</summary>
    private static readonly HashSet<string> CommonFields =
        new(StringComparer.Ordinal) { "name", "description", "license", "compatibility", "metadata" };

    private const string CodexMetadataFile = "agents/openai.yaml";
    private const int MaxFiles = 5_000;
    private const long MaxBytes = 200L * 1024 * 1024;

    public override IReadOnlyList<PortableSkill> ReadItems(string home)
    {
        var root = new DirectoryInfo(RootIn(home));
        if (!root.Exists || root.LinkTarget is not null) return [];

        var budget = new Budget();
        return root.EnumerateDirectories()
            .Where(folder => folder.LinkTarget is null && !folder.Name.StartsWith('.') && !(skips?.Invoke(folder) ?? false))
            .Where(folder => File.Exists(Path.Combine(folder.FullName, PortableSkill.Manifest)))
            .OrderBy(folder => folder.Name, StringComparer.Ordinal)
            .Select(folder => new PortableSkill(folder.Name, Files(folder, budget)))
            .ToList();
    }

    public override bool Has(string home, string name)
    {
        return Directory.Exists(FolderIn(home, name));
    }

    public override bool HoldsItem(string home, PortableSkill item)
    {
        var folder = new DirectoryInfo(FolderIn(home, item.Name));
        if (!folder.Exists) return false;

        var current = Files(folder, new Budget());
        return current.Count == item.Files.Count && current.Zip(item.Files)
            .All(pair => pair.First.Path == pair.Second.Path && pair.First.Content.AsSpan().SequenceEqual(pair.Second.Content));
    }

    public override void BackUp(string home, string name, string backupFolder)
    {
        var folder = new DirectoryInfo(FolderIn(home, name));
        if (!folder.Exists) return;

        foreach (var file in Files(folder, new Budget()))
        {
            var copy = Path.Combine(backupFolder, relativePath, name, file.Path.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.WriteAllBytes(copy, file.Content);
        }
    }

    public override void WriteItem(string home, PortableSkill item)
    {
        var folder = FolderIn(home, item.Name);
        var wanted = item.Files.Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        if (Directory.Exists(folder))
            foreach (var stale in Files(new DirectoryInfo(folder), new Budget()).Where(file => !wanted.Contains(file.Path)))
                Delete(folder, stale.Path);

        foreach (var file in item.Files)
            SharedFile.WriteAllBytesAtomic(Path.Combine(folder, file.Path.Replace('/', Path.DirectorySeparatorChar)),
                file.Content);
    }

    public override IReadOnlyList<string> Watched(string home)
    {
        return [RootIn(home)];
    }

    /// <summary>Deletes the skill's folder; one the folder leaves alone (synced from claude.ai, a link) stays.</summary>
    public override void Remove(string home, string name)
    {
        var folder = FolderIn(home, name);
        if (Directory.Exists(folder) && !IsLeftAlone(home, name)) Directory.Delete(folder, true);
    }

    /// <summary>A skill the folder keeps under that name and leaves alone (one synced from claude.ai) is not replaced.</summary>
    protected override IReadOnlyList<IReadOnlyList<ToolkitNote>> NotesFor(string home, IReadOnlyList<PortableSkill> items)
    {
        return items.Select(item => IsLeftAlone(home, item.Name)
                ? [new ToolkitNote(ToolkitNoteKind.Protected)]
                : NotesFor(item))
            .ToList();
    }

    protected override IReadOnlyList<ToolkitNote> NotesFor(PortableSkill item)
    {
        var notes = new List<ToolkitNote>();
        if (!traits.HasFlag(SkillTraits.ClaudeExtras))
        {
            var manifest = Frontmatter.Parse(item.ManifestText);
            var own = manifest.Keys.Where(key => !CommonFields.Contains(key)).ToList();
            if (own.Count > 0) notes.Add(new ToolkitNote(ToolkitNoteKind.AgentOnlyFields, string.Join(", ", own)));
            if (manifest.Body.Contains("!`", StringComparison.Ordinal))
                notes.Add(new ToolkitNote(ToolkitNoteKind.ShellInjection));
            if (manifest.Body.Contains("$ARGUMENTS", StringComparison.Ordinal) ||
                manifest.Body.Contains("${CLAUDE_", StringComparison.Ordinal))
                notes.Add(new ToolkitNote(ToolkitNoteKind.AgentVariables));
        }

        if (!traits.HasFlag(SkillTraits.CodexMetadata) && item.Files.Any(file => file.Path == CodexMetadataFile))
            notes.Add(new ToolkitNote(ToolkitNoteKind.CodexMetadata));

        return notes;
    }

    private bool IsLeftAlone(string home, string name)
    {
        var folder = new DirectoryInfo(FolderIn(home, name));
        return folder.Exists && (folder.LinkTarget is not null || (skips?.Invoke(folder) ?? false));
    }

    /// <summary>A file removed leaves no empty folder behind inside the skill.</summary>
    private static void Delete(string folder, string path)
    {
        var file = Path.Combine(folder, path.Replace('/', Path.DirectorySeparatorChar));
        File.Delete(file);
        for (var parent = Path.GetDirectoryName(file);
             parent is not null && parent.Length > folder.Length && !Directory.EnumerateFileSystemEntries(parent).Any();
             parent = Path.GetDirectoryName(parent))
            Directory.Delete(parent);
    }

    private static List<PortableFile> Files(DirectoryInfo folder, Budget budget)
    {
        var files = new List<PortableFile>();
        Collect(folder, "", files, budget);
        files.Sort((one, other) => string.CompareOrdinal(one.Path, other.Path));
        return files;
    }

    private static void Collect(DirectoryInfo folder, string prefix, List<PortableFile> files, Budget budget)
    {
        foreach (var entry in folder.EnumerateFileSystemInfos().Where(entry => entry.LinkTarget is null))
            switch (entry)
            {
                case FileInfo file:
                    var content = File.ReadAllBytes(file.FullName);
                    budget.Take(content.Length);
                    files.Add(new PortableFile(prefix + file.Name, content));
                    break;
                case DirectoryInfo child:
                    Collect(child, $"{prefix}{child.Name}/", files, budget);
                    break;
            }
    }

    private string RootIn(string home)
    {
        return Path.Combine(home, relativePath);
    }

    private string FolderIn(string home, string name)
    {
        return Path.Combine(RootIn(home), PortableNames.FolderName(name));
    }

    /// <summary>Stops the read of a folder that holds far more than skills.</summary>
    private sealed class Budget
    {
        private long _bytes;
        private int _files;

        public void Take(long bytes)
        {
            _files++;
            _bytes += bytes;
            if (_files > MaxFiles || _bytes > MaxBytes)
                throw new IOException(
                    $"The skills hold more than {MaxFiles} files or {MaxBytes / (1024 * 1024)} MB to copy.");
        }
    }
}
