using System.Globalization;
using System.Text.Json;
using AgentsTray.Core.IO;

namespace AgentsTray.Core.Sessions;

/// <summary>Written by the CLI for each claude process it starts, so the card knows the subscription at once.</summary>
public sealed record LaunchMarker(int Pid, string AccountId, DateTimeOffset StartedAt);

public sealed class LaunchMarkerStore(string directory)
{
    public void Write(LaunchMarker marker)
    {
        if (marker.Pid <= 0 || !Ids.IsAccountId(marker.AccountId))
        {
            throw new ArgumentException("A launch marker needs a pid and a valid account id.", nameof(marker));
        }

        SharedFile.WriteAllTextAtomic(PathFor(marker.Pid), JsonSerializer.Serialize(marker, JsonOptions.Compact));
    }

    public LaunchMarker? Read(int pid)
    {
        var path = PathFor(pid);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var marker = JsonSerializer.Deserialize<LaunchMarker>(SharedFile.ReadAllText(path), JsonOptions.Compact);
            return marker is not null && marker.Pid == pid && Ids.IsAccountId(marker.AccountId) ? marker : null;
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Delete(int pid) => SharedFile.TryDelete(PathFor(pid));

    /// <summary>Deletes the markers whose pid matches; returns how many went.</summary>
    public int RemoveWhere(Func<int, bool> shouldRemove)
    {
        if (!Directory.Exists(directory))
        {
            return 0;
        }

        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
        {
            if (int.TryParse(Path.GetFileNameWithoutExtension(file), NumberStyles.None, CultureInfo.InvariantCulture, out var pid)
                && shouldRemove(pid) && SharedFile.TryDelete(file))
            {
                removed++;
            }
        }

        return removed;
    }

    private string PathFor(int pid) => Path.Combine(directory, pid.ToString(CultureInfo.InvariantCulture) + ".json");
}
