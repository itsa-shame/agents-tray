using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;
using AgentsTray.Core.Services.Subscriptions.Transfer.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer.Codex;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Core.Services.Toolkit;
using AgentsTray.Core.Services.Toolkit.Local;
using AgentsTray.Core.Services.Toolkit.Models;
using AgentsTray.Core.Services.Toolkit.Store;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Services.Toolkit;

/// <summary>Scratch folders of the three agents, the toolkit's files and its sync, for the toolkit's tests.</summary>
public sealed class ToolkitKit : IDisposable
{
    public ToolkitKit()
    {
        Files = new ToolkitFiles(_dir.Combine("data", "toolkit"));
        Sync = new ToolkitSync(Files, TimeProvider.System, NullLogger<ToolkitSync>.Instance);
    }

    public ToolkitFiles Files { get; }

    public ToolkitSync Sync { get; }

    public string Backups => _dir.Combine("data", "sync-backups");

    private readonly TempDir _dir = new();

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

    private LocalToolkitFolder Folder(string name, IReadOnlyList<IPortableStore> stores, HostOs os)
    {
        var id = "local/" + name;
        return new LocalToolkitFolder(id, _dir.Combine(name), stores, os,
            item => item is PortableServer { Name: "ai-memory" },
            label => ToolkitBackups.FolderOf(Backups, label, id));
    }
}
