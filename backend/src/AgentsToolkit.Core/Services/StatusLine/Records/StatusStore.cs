using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain;

namespace AgentsToolkit.Core.Services.StatusLine.Records;

/// <summary>One file per session under the app's status folder; the newest write wins.</summary>
public sealed class StatusStore(string directory)
{
    public void Write(StatusRecord record)
    {
        if (!Ids.IsSessionId(record.SessionId) || !Ids.IsAccountId(record.AccountId))
            throw new ArgumentException("The record has an unsafe session or account id.", nameof(record));

        SharedFile.WriteAllTextAtomic(Path.Combine(directory, record.SessionId + ".json"),
            JsonSerializer.Serialize(record, JsonOptions.Compact));
    }

    public IReadOnlyList<StatusRecord> ReadAll()
    {
        if (!Directory.Exists(directory)) return [];

        return Directory.EnumerateFiles(directory, "*.json").Select(TryRead).OfType<StatusRecord>().ToList();
    }

    /// <summary>Deletes records last seen before <paramref name="now" /> minus <paramref name="maxAge" />.</summary>
    public int Prune(TimeSpan maxAge, DateTimeOffset now)
    {
        var cutoff = now - maxAge;
        return ReadAll()
            .Where(record => record.ObservedAt < cutoff)
            .Count(record => SharedFile.TryDelete(Path.Combine(directory, record.SessionId + ".json")));
    }

    private static StatusRecord? TryRead(string path)
    {
        try
        {
            var record = JsonSerializer.Deserialize<StatusRecord>(SharedFile.ReadAllText(path), JsonOptions.Compact);
            return record is not null && Ids.IsSessionId(record.SessionId) && Ids.IsAccountId(record.AccountId)
                   && Path.GetFileNameWithoutExtension(path) == record.SessionId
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