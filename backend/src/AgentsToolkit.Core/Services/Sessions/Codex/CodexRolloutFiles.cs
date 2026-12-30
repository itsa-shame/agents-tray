using System.Globalization;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.Services.Sessions.Models;

namespace AgentsToolkit.Core.Services.Sessions.Codex;

/// <summary>
///     Lists Codex rollouts: sessions/YYYY/MM/DD/rollout-YYYY-MM-DDThh-mm-ss-&lt;thread id&gt;.jsonl, newest folders
///     first.
/// </summary>
public static partial class CodexRolloutFiles
{
    /// <summary>Rollouts of the newest <paramref name="maxDays" /> day folders (compressed .jsonl.zst files are skipped).</summary>
    public static IReadOnlyList<CodexRolloutFile> Recent(string sessionsDir, int maxDays)
    {
        try
        {
            return DayFolders(sessionsDir).Take(maxDays)
                .SelectMany(folder =>
                    new DirectoryInfo(folder).EnumerateFiles("rollout-*.jsonl", SearchOption.TopDirectoryOnly))
                .Select(file => (File: file, Match: RolloutName().Match(file.Name)))
                .Where(item => item.Match.Success)
                .Select(item => new CodexRolloutFile(item.File.FullName, item.Match.Groups["id"].Value,
                    item.File.LastWriteTimeUtc, item.File.Length))
                .OrderByDescending(file => file.LastWriteUtc)
                .ToList();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>Day folders, newest first: the folder names are the date (local time).</summary>
    internal static IEnumerable<string> DayFolders(string sessionsDir)
    {
        if (!Directory.Exists(sessionsDir)) yield break;

        foreach (var year in NumberedChildren(sessionsDir, 4))
        foreach (var month in NumberedChildren(year, 2))
        foreach (var day in NumberedChildren(month, 2))
            yield return day;
    }

    private static IEnumerable<string> NumberedChildren(string folder, int digits)
    {
        return Directory.EnumerateDirectories(folder)
            .Select(path => (Path: path, Name: Path.GetFileName(path)))
            .Where(item =>
                item.Name.Length == digits &&
                int.TryParse(item.Name, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            .OrderByDescending(item => item.Name, StringComparer.Ordinal)
            .Select(item => item.Path);
    }

    [GeneratedRegex(
        @"\Arollout-\d{4}-\d{2}-\d{2}T\d{2}-\d{2}-\d{2}-(?<id>[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12})(?:_[0-9A-Za-z-]{1,64})?\.jsonl\z")]
    private static partial Regex RolloutName();
}