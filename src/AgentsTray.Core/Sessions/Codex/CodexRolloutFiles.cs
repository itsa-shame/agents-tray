using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using AgentsTray.Core.IO;

namespace AgentsTray.Core.Sessions.Codex;

/// <summary>A rollout file and the thread id in its name.</summary>
public sealed record CodexRolloutFile(string Path, string ThreadId, DateTime LastWriteUtc, long Length);

/// <summary>Lists Codex rollouts: sessions/YYYY/MM/DD/rollout-YYYY-MM-DDThh-mm-ss-&lt;thread id&gt;.jsonl, newest folders first.</summary>
public static partial class CodexRolloutFiles
{
    /// <summary>Rollouts of the newest <paramref name="maxDays"/> day folders (compressed .jsonl.zst files are skipped).</summary>
    public static IReadOnlyList<CodexRolloutFile> Recent(string sessionsDir, int maxDays)
    {
        try
        {
            return DayFolders(sessionsDir).Take(maxDays)
                .SelectMany(folder => new DirectoryInfo(folder).EnumerateFiles("rollout-*.jsonl", SearchOption.TopDirectoryOnly))
                .Select(file => (File: file, Match: RolloutName().Match(file.Name)))
                .Where(item => item.Match.Success)
                .Select(item => new CodexRolloutFile(item.File.FullName, item.Match.Groups["id"].Value, item.File.LastWriteTimeUtc, item.File.Length))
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
        if (!Directory.Exists(sessionsDir))
        {
            yield break;
        }

        foreach (var year in NumberedChildren(sessionsDir, 4))
        {
            foreach (var month in NumberedChildren(year, 2))
            {
                foreach (var day in NumberedChildren(month, 2))
                {
                    yield return day;
                }
            }
        }
    }

    private static IEnumerable<string> NumberedChildren(string folder, int digits) =>
        Directory.EnumerateDirectories(folder)
            .Select(path => (Path: path, Name: Path.GetFileName(path)))
            .Where(item => item.Name.Length == digits && int.TryParse(item.Name, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            .OrderByDescending(item => item.Name, StringComparer.Ordinal)
            .Select(item => item.Path);

    [GeneratedRegex(@"\Arollout-\d{4}-\d{2}-\d{2}T\d{2}-\d{2}-\d{2}-(?<id>[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12})(?:_[0-9A-Za-z-]{1,64})?\.jsonl\z")]
    private static partial Regex RolloutName();
}

/// <summary>Thread names given with /rename: session_index.jsonl, one <c>{"id","thread_name"}</c> line per change.</summary>
public sealed class CodexSessionIndex(string path)
{
    private const int MaxBytes = 1024 * 1024;
    private const int MaxNameLength = 200;

    // One reference, so a reader on another thread never sees a half-updated entry.
    private Snapshot _cached = new(-1, DateTime.MinValue, ImmutableDictionary<string, string>.Empty);

    public IReadOnlyDictionary<string, string> Names()
    {
        var info = new FileInfo(path);
        if (!info.Exists)
        {
            return ImmutableDictionary<string, string>.Empty;
        }

        var cached = _cached;
        if (cached.Length == info.Length && cached.Write == info.LastWriteTimeUtc)
        {
            return cached.Names;
        }

        IReadOnlyList<string> lines;
        try
        {
            lines = TailReader.Read(path, MaxBytes).Lines;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return cached.Names;
        }

        var names = Parse(lines);
        _cached = new Snapshot(info.Length, info.LastWriteTimeUtc, names);
        return names;
    }

    private sealed record Snapshot(long Length, DateTime Write, ImmutableDictionary<string, string> Names);

    internal static ImmutableDictionary<string, string> Parse(IEnumerable<string> lines)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
        {
            using var document = JsonRead.TryParse(line);
            var id = document?.RootElement.Str("id");
            var name = document?.RootElement.Str("thread_name")?.Trim();
            if (!Ids.IsSessionId(id))
            {
                continue;
            }

            if (string.IsNullOrEmpty(name))
            {
                builder.Remove(id!);
            }
            else
            {
                builder[id!] = name.Length > MaxNameLength ? name[..MaxNameLength] : name;
            }
        }

        return builder.ToImmutable();
    }
}
