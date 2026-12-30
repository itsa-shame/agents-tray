using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain;

namespace AgentsToolkit.Core.Services.StatusLine.Records;

/// <summary>
///     Antigravity status records under the app's data folder, one file per conversation; a process
///     that has no conversation yet gets a placeholder file, dropped once its conversation is known.
/// </summary>
public sealed class AgyStatusStore(string directory)
{
    public void Write(AgyStatusRecord record)
    {
        if (!Ids.IsSessionId(record.Key)) throw new ArgumentException("The record has an unsafe key.", nameof(record));

        SharedFile.WriteAllTextAtomic(PathFor(record.Key), JsonSerializer.Serialize(record, JsonOptions.Compact));
        if (record.ConversationId is not null && record.Pid is { } pid)
            SharedFile.TryDelete(PathFor(AgyStatusParser.KeyForProcess(pid)));
    }

    public IReadOnlyList<AgyStatusRecord> ReadAll()
    {
        if (!Directory.Exists(directory)) return [];

        return Directory.EnumerateFiles(directory, "*.json").Select(TryRead).OfType<AgyStatusRecord>().ToList();
    }

    /// <summary>Deletes records last seen before <paramref name="now" /> minus <paramref name="maxAge" />.</summary>
    public int Prune(TimeSpan maxAge, DateTimeOffset now)
    {
        var cutoff = now - maxAge;
        return ReadAll()
            .Where(record => record.ObservedAt < cutoff)
            .Count(record => SharedFile.TryDelete(PathFor(record.Key)));
    }

    private string PathFor(string key)
    {
        return Path.Combine(directory, key + ".json");
    }

    private static AgyStatusRecord? TryRead(string path)
    {
        try
        {
            var record = JsonSerializer.Deserialize<AgyStatusRecord>(SharedFile.ReadAllText(path), JsonOptions.Compact);
            return record is not null && Ids.IsSessionId(record.Key) &&
                   Path.GetFileNameWithoutExtension(path) == record.Key
                   && record.Cwd is { Length: > 0 } && record.Quota is not null
                ? record
                : null;
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException
                                          or NotSupportedException)
        {
            return null;
        }
    }
}