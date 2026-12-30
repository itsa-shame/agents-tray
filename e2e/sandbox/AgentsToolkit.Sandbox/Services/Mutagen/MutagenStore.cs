using System.Diagnostics;
using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Mutagen.Models;

namespace AgentsToolkit.Sandbox.Services.Mutagen;

/// <summary>
///     The Mutagen stand-in's data in its data folder (<c>MUTAGEN_DATA_DIRECTORY</c>, the tray's own:
///     <c>&lt;data&gt;/mutagen/data</c>), under <c>sandbox/</c>: the daemon's pid (a command fails as Mutagen's does while
///     no daemon answers), its stop request, each session and its ancestors. Each change is made under the session's lock.
/// </summary>
public sealed class MutagenStore(string dataDirectory)
{
    public string Folder { get; } = Path.Combine(dataDirectory, "sandbox");

    public string DaemonFile => Path.Combine(Folder, "daemon.pid");

    public string StopFile => Path.Combine(Folder, "daemon.stop");

    public const string Variable = "MUTAGEN_DATA_DIRECTORY";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static MutagenStore? FromEnvironment()
    {
        return Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } folder ? new MutagenStore(folder) : null;
    }

    /// <summary>Whether a daemon of this data folder runs.</summary>
    public bool DaemonRuns()
    {
        if (!File.Exists(DaemonFile)) return false;

        try
        {
            using var process = Process.GetProcessById(int.Parse(File.ReadAllText(DaemonFile).Trim(), System.Globalization.CultureInfo.InvariantCulture));
            return !process.HasExited;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException or IOException)
        {
            return false;
        }
    }

    public IReadOnlyList<SyncSession> List()
    {
        return Directory.Exists(Folder)
            ? Directory.EnumerateFiles(Folder, "*.session.json").Select(Read).OfType<SyncSession>()
                .OrderBy(session => session.Name, StringComparer.Ordinal).ToList()
            : [];
    }

    public SyncSession? Find(string nameOrId)
    {
        return List().FirstOrDefault(session => session.Name == nameOrId || session.Identifier == nameOrId);
    }

    public void Save(SyncSession session)
    {
        Directory.CreateDirectory(Folder);
        SharedFile.WriteAllTextAtomic(SessionFile(session.Name), JsonSerializer.Serialize(session, Json));
    }

    /// <summary>
    ///     The session changed under its lock; null when it is gone. Named by its name or its identifier, as Mutagen's own
    ///     commands take either (the tray names a session by its identifier).
    /// </summary>
    public SyncSession? Update(string nameOrId, Func<SyncSession, SyncSession> change)
    {
        var name = Find(nameOrId)?.Name ?? nameOrId;
        using var held = FileLock.For(SessionFile(name));
        if (Read(SessionFile(name)) is not { } session) return null;

        var next = change(session);
        Save(next);
        return next;
    }

    /// <summary>
    ///     Held through a cycle of the session, and by its removal: a session ended by <c>terminate</c> touches no file
    ///     any more, as Mutagen's, whose loop is stopped before the command answers.
    /// </summary>
    public IDisposable Cycling(string name)
    {
        return FileLock.For(Path.Combine(Folder, name + ".cycle"));
    }

    public void Remove(string name)
    {
        using var cycle = Cycling(name);
        using var held = FileLock.For(SessionFile(name));
        SharedFile.TryDelete(SessionFile(name));
        SharedFile.TryDelete(AncestorFile(name));
    }

    public IReadOnlyDictionary<string, SyncEntry> Ancestors(string name)
    {
        var file = AncestorFile(name);
        return File.Exists(file)
            ? JsonSerializer.Deserialize<Dictionary<string, SyncEntry>>(SharedFile.ReadAllText(file), Json) ?? []
            : new Dictionary<string, SyncEntry>();
    }

    public void SaveAncestors(string name, Dictionary<string, SyncEntry> ancestors)
    {
        SharedFile.WriteAllTextAtomic(AncestorFile(name), JsonSerializer.Serialize(ancestors, Json));
    }

    private string SessionFile(string name) => Path.Combine(Folder, name + ".session.json");

    private string AncestorFile(string name) => Path.Combine(Folder, name + ".ancestor.json");

    private static SyncSession? Read(string file)
    {
        try
        {
            return File.Exists(file) ? JsonSerializer.Deserialize<SyncSession>(SharedFile.ReadAllText(file), Json) : null;
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
            return null;
        }
    }
}
