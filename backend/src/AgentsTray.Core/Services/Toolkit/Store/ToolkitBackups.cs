using System.Globalization;
using AgentsTray.Core.Services.Subscriptions.Transfer.Helpers;

namespace AgentsTray.Core.Services.Toolkit.Store;

/// <summary>
///     Where the toolkit's passes keep what they replace or remove (docs/shared-toolkit/PLAN.md, K8): a folder per pass
///     in the sync backups, <c>toolkit-&lt;yyyyMMdd-HHmmss&gt;</c>, with a folder per subscription in it. A pass's
///     folder older than <see cref="Kept" /> is removed when the backend starts.
/// </summary>
public static class ToolkitBackups
{
    public static readonly TimeSpan Kept = TimeSpan.FromDays(30);

    private const string Prefix = "toolkit-";
    private const string Stamp = "yyyyMMdd-HHmmss";

    /// <summary>The label of a pass started at <paramref name="now" /> (local time, as the other sync backups).</summary>
    public static string LabelOf(DateTimeOffset now)
    {
        return now.ToLocalTime().ToString(Stamp, CultureInfo.InvariantCulture);
    }

    /// <summary>The backup folder of one subscription's folder in a pass.</summary>
    public static string FolderOf(string backupsRoot, string label, string folderId)
    {
        return Path.Combine(backupsRoot, Prefix + label, PortableNames.FileName(folderId));
    }

    /// <summary>Removes the passes' folders older than <see cref="Kept" />; another folder stays.</summary>
    /// <returns>How many were removed.</returns>
    public static int Prune(string backupsRoot, DateTimeOffset now)
    {
        if (!Directory.Exists(backupsRoot)) return 0;

        var removed = 0;
        foreach (var folder in Directory.EnumerateDirectories(backupsRoot, Prefix + "*"))
            if (DateTime.TryParseExact(Path.GetFileName(folder)[Prefix.Length..], Stamp, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal, out var made) &&
                now - new DateTimeOffset(made) > Kept)
            {
                Directory.Delete(folder, true);
                removed++;
            }

        return removed;
    }
}
