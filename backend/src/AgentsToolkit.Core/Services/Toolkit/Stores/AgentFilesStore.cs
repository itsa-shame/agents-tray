using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Stores;

/// <summary>
///     An agent's subagents, a file each under <paramref name="relativePath" /> of its folder, read and written through
///     the agent's <paramref name="format" />. An agent is found by the name inside its file, so the file that holds it
///     is the one replaced whatever it is called; a new agent's file is its name with the format's extension at the top
///     of the folder. An agent written from its own format goes as it was; from another, over the folder's own file of
///     it, which keeps that file's other settings (docs/shared-toolkit/PLAN.md, K7 and K10). Of two files that name one
///     agent the first by path counts, and a file that is no agent (no name or description) is left alone.
/// </summary>
/// <param name="relativePath">Claude Code and Codex: <c>agents</c>; Antigravity: <c>config/agents</c>.</param>
public sealed class AgentFilesStore(string relativePath, IAgentFileFormat format)
    : PortableStore<PortableAgent>(ToolkitKind.Agents)
{
    public override string NativeFormat => format.Name;

    public override IReadOnlyList<PortableAgent> ReadItems(string home)
    {
        return Entries(home).Select(entry => entry.Agent).OrderBy(agent => agent.Name, StringComparer.Ordinal).ToList();
    }

    public override bool Has(string home, string name)
    {
        return EntryOf(home, name) is not null;
    }

    public override bool HoldsItem(string home, PortableAgent item)
    {
        return EntryOf(home, item.Name) is { } entry && PortableNames.SameText(entry.Text, TextOf(item, entry.Text));
    }

    public override void BackUp(string home, string name, string backupFolder)
    {
        if (EntryOf(home, name) is { } entry)
            BackUpFile(entry.Location, backupFolder,
                Path.GetRelativePath(Path.GetFullPath(home), entry.Location).Replace('\\', '/'));
    }

    public override void WriteItem(string home, PortableAgent item)
    {
        var entry = EntryOf(home, item.Name);
        SharedFile.WriteAllTextAtomic(entry?.Location ?? NewFile(home, item.Name), TextOf(item, entry?.Text));
    }

    public override IReadOnlyList<string> Watched(string home)
    {
        return [RootIn(home)];
    }

    /// <summary>Deletes the agent's file, and the agent's own folder when that leaves it empty.</summary>
    public override void Remove(string home, string name)
    {
        if (EntryOf(home, name) is not { } entry) return;

        File.Delete(entry.Location);
        var folder = Path.GetDirectoryName(entry.Location)!;
        if (!string.Equals(Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(RootIn(home)).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase) &&
            !Directory.EnumerateFileSystemEntries(folder).Any())
            Directory.Delete(folder);
    }

    protected override IReadOnlyList<ToolkitNote> NotesFor(PortableAgent item)
    {
        return item.NativeIn(format.Name) is null && item.Extras.Count > 0
            ? [new ToolkitNote(ToolkitNoteKind.AgentOnlyFields, string.Join(", ", item.Extras))]
            : [];
    }

    /// <summary>The agent's own text where it came from this format, so nothing of it is lost; else composed.</summary>
    private string TextOf(PortableAgent item, string? over)
    {
        return item.NativeIn(format.Name) ?? format.Compose(item, over);
    }

    /// <exception cref="IOException">A file cannot be read, or is not in the format.</exception>
    private List<Entry> Entries(string home)
    {
        var root = new DirectoryInfo(RootIn(home));
        if (!root.Exists || root.LinkTarget is not null) return [];

        var entries = new List<Entry>();
        foreach (var file in format.Files(root).OrderBy(file => file.FullName, StringComparer.Ordinal))
        {
            var text = SharedFile.ReadAllText(file.FullName);
            PortableAgent? agent;
            try
            {
                agent = format.Parse(text);
            }
            catch (FormatException error)
            {
                throw new IOException($"{file.FullName}: {error.Message}", error);
            }

            if (agent is null || entries.Exists(entry => entry.Agent.Name == agent.Name)) continue;

            entries.Add(new Entry(file.FullName, text, agent with { Native = new PortableNative(format.Name, text) }));
        }

        return entries;
    }

    private Entry? EntryOf(string home, string name)
    {
        return Entries(home).Find(entry => entry.Agent.Name == name);
    }

    /// <summary>A file for an agent the folder lacks: its name, numbered when a file that is no agent has that name.</summary>
    private string NewFile(string home, string name)
    {
        var stem = Path.Combine(RootIn(home), PortableNames.FileName(name));
        var path = stem + format.Extension;
        for (var number = 2; File.Exists(path); number++) path = $"{stem}-{number}{format.Extension}";
        return path;
    }

    private string RootIn(string home)
    {
        return Path.Combine(home, relativePath);
    }

    /// <summary>A file that holds an agent: where it is, its text, and the agent read from it.</summary>
    private sealed record Entry(string Location, string Text, PortableAgent Agent);
}
