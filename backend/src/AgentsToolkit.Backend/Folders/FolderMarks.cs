using System.Text.Json;
using System.Text.Json.Serialization;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Config.Machines;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     When each mapping's files and history last moved, and from which side (<see cref="FolderMark" />): what this
///     computer saw happen, kept from run to run in <c>&lt;data&gt;/folders/marks.json</c>. It is no setting, so it is not in
///     the settings database, and losing the file loses only these lines of the folders page. A file that cannot be read
///     or written is logged and never stops the synchronization.
/// </summary>
internal sealed class FolderMarks(string file, ILogger logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly Lock _gate = new();
    private Dictionary<FolderMappingKey, FolderMark>? _marks;

    /// <summary>The mapping's mark; an empty one when nothing was seen yet.</summary>
    public FolderMark Of(FolderMappingKey key)
    {
        lock (_gate)
        {
            return Loaded().GetValueOrDefault(key) ?? FolderMark.None;
        }
    }

    /// <summary>The mapping's mark changed and saved.</summary>
    public void Set(FolderMappingKey key, Func<FolderMark, FolderMark> change)
    {
        lock (_gate)
        {
            var marks = Loaded();
            marks[key] = change(marks.GetValueOrDefault(key) ?? FolderMark.None);
            Save(marks);
        }
    }

    /// <summary>A mapping that went takes its mark with it.</summary>
    public void Forget(FolderMappingKey key)
    {
        lock (_gate)
        {
            var marks = Loaded();
            if (marks.Remove(key)) Save(marks);
        }
    }

    private Dictionary<FolderMappingKey, FolderMark> Loaded()
    {
        if (_marks is not null) return _marks;

        _marks = [];
        try
        {
            if (!File.Exists(file)) return _marks;

            var entries = JsonSerializer.Deserialize<List<Entry>>(SharedFile.ReadAllText(file), Json) ?? [];
            foreach (var entry in entries.Where(entry => entry is { MachineId.Length: > 0, LocalFolder.Length: > 0 }))
                _marks[new FolderMappingKey(entry.MachineId, entry.LocalFolder)] = new FolderMark(entry.SyncedAt,
                    entry.SyncedFrom, entry.HistoryMovedAt, entry.HistoryMovedFrom);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning("folders: {File} does not read ({Message}); the last synchronization times start again",
                file, error.Message);
        }

        return _marks;
    }

    private void Save(Dictionary<FolderMappingKey, FolderMark> marks)
    {
        var entries = marks
            .OrderBy(pair => pair.Key.MachineId, StringComparer.Ordinal)
            .ThenBy(pair => pair.Key.LocalFolder, StringComparer.Ordinal)
            .Select(pair => new Entry(pair.Key.MachineId, pair.Key.LocalFolder, pair.Value.SyncedAt,
                pair.Value.SyncedFrom, pair.Value.HistoryMovedAt, pair.Value.HistoryMovedFrom))
            .ToList();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            SharedFile.WriteAllTextAtomic(file, JsonSerializer.Serialize(entries, Json));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("folders: {File} could not be written: {Message}", file, error.Message);
        }
    }

    /// <summary>A mark as the file holds it.</summary>
    private sealed record Entry(
        string MachineId,
        string LocalFolder,
        DateTimeOffset? SyncedAt,
        Domain.Folders.FolderSource? SyncedFrom,
        DateTimeOffset? HistoryMovedAt,
        Domain.Folders.FolderSource? HistoryMovedFrom);
}
