using System.Collections.Immutable;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain;

namespace AgentsToolkit.Core.Services.Sessions.Codex;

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
        if (!info.Exists) return ImmutableDictionary<string, string>.Empty;

        var cached = _cached;
        if (cached.Length == info.Length && cached.Write == info.LastWriteTimeUtc) return cached.Names;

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

    internal static ImmutableDictionary<string, string> Parse(IEnumerable<string> lines)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
        {
            using var document = JsonRead.TryParse(line);
            var id = document?.RootElement.Str("id");
            var name = document?.RootElement.Str("thread_name")?.Trim();
            if (!Ids.IsSessionId(id)) continue;

            if (string.IsNullOrEmpty(name))
                builder.Remove(id!);
            else
                builder[id!] = name.Length > MaxNameLength ? name[..MaxNameLength] : name;
        }

        return builder.ToImmutable();
    }

    private sealed record Snapshot(long Length, DateTime Write, ImmutableDictionary<string, string> Names);
}