using System.Collections.Immutable;
using AgentsTray.Core.Paths;

namespace AgentsTray.Core.Sessions;

/// <summary>
/// Remembers transcript facts per file (by size and write time) and where each session's
/// transcript lives, so a refresh only reads what changed. Safe to share between threads.
/// </summary>
public sealed class TranscriptCache
{
    private ImmutableDictionary<string, Entry> _facts = ImmutableDictionary.Create<string, Entry>(StringComparer.OrdinalIgnoreCase);
    private ImmutableDictionary<string, string> _locations = ImmutableDictionary<string, string>.Empty;

    public TranscriptFacts Get(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists)
        {
            return TranscriptFacts.Empty;
        }

        if (_facts.TryGetValue(path, out var cached) && cached.Length == info.Length && cached.WriteTimeUtc == info.LastWriteTimeUtc)
        {
            return cached.Facts;
        }

        var facts = TranscriptReader.Read(path);
        ImmutableInterlocked.Update(ref _facts, map => map.SetItem(path, new Entry(info.Length, info.LastWriteTimeUtc, facts)));
        return facts;
    }

    /// <summary>The transcript of a session: the project folder named after its cwd, else any project folder.</summary>
    public string? Locate(ClaudePaths paths, string sessionId, string cwd)
    {
        if (_locations.TryGetValue(sessionId, out var known) && File.Exists(known))
        {
            return known;
        }

        var fileName = sessionId + ".jsonl";
        var found = FindExpected(paths, cwd, fileName) ?? Search(paths.ProjectsDir, fileName);
        if (found is not null)
        {
            ImmutableInterlocked.Update(ref _locations, map => map.SetItem(sessionId, found));
        }

        return found;
    }

    private static string? FindExpected(ClaudePaths paths, string cwd, string fileName)
    {
        if (cwd.Length == 0)
        {
            return null;
        }

        var expected = Path.Combine(paths.ProjectDirFor(cwd), fileName);
        return File.Exists(expected) ? expected : null;
    }

    private static string? Search(string projectsDir, string fileName)
    {
        try
        {
            return Directory.Exists(projectsDir)
                ? Directory.EnumerateDirectories(projectsDir)
                    .Select(dir => Path.Combine(dir, fileName))
                    .FirstOrDefault(File.Exists)
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private sealed record Entry(long Length, DateTime WriteTimeUtc, TranscriptFacts Facts);
}
