using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Toolkit;
using AgentsTray.Core.Services.Toolkit.Abstractions;
using AgentsTray.Core.Services.Toolkit.Antigravity;
using AgentsTray.Core.Services.Toolkit.Claude;
using AgentsTray.Core.Services.Toolkit.Codex;
using AgentsTray.Core.Services.Toolkit.Files;
using AgentsTray.Core.Services.Toolkit.History;
using AgentsTray.Core.Services.Toolkit.Local;
using AgentsTray.Core.Services.Toolkit.Models;
using AgentsTray.Core.Tests.Services.Toolkit.History;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Services.Toolkit;

/// <summary>Scratch folders of the three agents, the toolkit's files and its sync, for the toolkit's tests.</summary>
public sealed class ToolkitKit : IDisposable
{
    public ToolkitFiles Files { get; }

    public ToolkitSync Sync { get; }

    public ToolkitJournal? Journal { get; }

    public JournalClock Clock { get; } = new();

    public string HistoryRoot => _dir.Combine("data", "toolkit-history");

    public string Backups => _dir.Combine("data", "sync-backups");

    private readonly TempDir _dir = new();

    /// <param name="history">With the toolkit's history (docs/toolkit-history/PLAN.md), on <see cref="Clock" />.</param>
    public ToolkitKit(bool history = false)
    {
        Files = new ToolkitFiles(_dir.Combine("data", "toolkit"));
        Journal = history ? new ToolkitJournal(HistoryRoot, Clock, Label) : null;
        Sync = new ToolkitSync(Files, TimeProvider.System, NullLogger<ToolkitSync>.Instance, Journal);
    }

    public void Dispose()
    {
        _dir.Dispose();
    }

    /// <summary>A Claude Code folder that is not the main one (its .claude.json is inside it).</summary>
    public LocalToolkitFolder Claude(string name, HostOs os = HostOs.Windows)
    {
        return Folder(name, ClaudePortable.Stores(new ClaudePaths(_dir.Combine("main"))), os);
    }

    public LocalToolkitFolder Codex(string name, HostOs os = HostOs.Windows)
    {
        return Folder(name, CodexPortable.Stores(), os);
    }

    public LocalToolkitFolder Agy(string name, HostOs os = HostOs.Windows)
    {
        return Folder(name, AgyPortable.Stores(), os);
    }

    public void Write(LocalToolkitFolder folder, string relativePath, string text)
    {
        var file = Path.Combine(folder.Home, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    public string Read(LocalToolkitFolder folder, string relativePath)
    {
        return File.ReadAllText(Path.Combine(folder.Home, relativePath.Replace('/', Path.DirectorySeparatorChar)));
    }

    public void Delete(LocalToolkitFolder folder, string relativePath)
    {
        var path = Path.Combine(folder.Home, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (Directory.Exists(path)) Directory.Delete(path, true);
        else File.Delete(path);
    }

    /// <summary>The folder's entries as written keys (<c>skills/review</c>), in ordinal order.</summary>
    public static IReadOnlyList<string> Keys(LocalToolkitFolder folder)
    {
        return folder.Read().Entries.Keys.Select(key => key.ToString()).Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>The folder's entry of the key, read through its agent's store.</summary>
    public static PortableItem Entry(LocalToolkitFolder folder, string key)
    {
        return folder.Read().Entries[ToolkitKey.Parse(key)].Item;
    }

    /// <summary>A folder's names in the history: <c>local/c1</c> is "Подписка c1" on this computer.</summary>
    public static FolderLabel Label(string folderId)
    {
        return new FolderLabel("Подписка " + folderId[(folderId.IndexOf('/') + 1)..], null);
    }

    private LocalToolkitFolder Folder(string name, IReadOnlyList<IPortableStore> stores, HostOs os)
    {
        var id = "local/" + name;
        return new LocalToolkitFolder(id, _dir.Combine(name), stores, os,
            item => item is PortableServer { Name: "ai-memory" },
            label => ToolkitBackups.FolderOf(Backups, label, id));
    }
}
