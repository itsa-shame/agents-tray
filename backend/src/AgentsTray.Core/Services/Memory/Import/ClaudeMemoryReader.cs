using System.Text.Json;
using AgentsTray.Core.IO;

namespace AgentsTray.Core.Services.Memory.Import;

/// <summary>
///     Claude Code's own memory read from one of its configuration folders (docs/shared-memory/PLAN.md, decision 11):
///     <c>projects/&lt;project folder&gt;/memory/*.md</c>, each note with its frontmatter (<c>name</c>,
///     <c>description</c>, and a <c>type</c> at the top or under <c>metadata</c>); the index <c>MEMORY.md</c> is not a
///     note. The project folder's name is the working folder with every other character as '-', which cannot be read
///     back, so the working folder is taken from one of the project's session files. Nothing is written.
/// </summary>
public static class ClaudeMemoryReader
{
    private const string Index = "MEMORY.md";
    private const string Fence = "---";

    /// <summary>How many lines of a session file are looked at for its working folder.</summary>
    private const int CwdLines = 40;

    /// <summary>The notes of a configuration folder, by project, then by file.</summary>
    /// <param name="projectOf">
    ///     The shared memory's project for a working folder (null: the session files name none): the name the
    ///     notes' project gets; the project folder's own name is given for the case that nothing better is known.
    /// </param>
    public static IReadOnlyList<ClaudeMemoryNote> Read(string configDir, Func<string?, string, string> projectOf)
    {
        var projects = new DirectoryInfo(Path.Combine(configDir, "projects"));
        if (!projects.Exists) return [];

        var notes = new List<ClaudeMemoryNote>();
        foreach (var folder in projects.EnumerateDirectories().OrderBy(folder => folder.Name, StringComparer.Ordinal))
        {
            var memory = new DirectoryInfo(Path.Combine(folder.FullName, "memory"));
            if (!memory.Exists || memory.LinkTarget is not null) continue;

            var files = memory.EnumerateFiles("*.md")
                .Where(file => file.LinkTarget is null && !file.Name.Equals(Index, StringComparison.OrdinalIgnoreCase))
                .OrderBy(file => file.Name, StringComparer.Ordinal)
                .ToList();
            if (files.Count == 0) continue;

            var project = projectOf(WorkingFolder(folder), folder.Name);
            notes.AddRange(files.Select(file => Note(project, file)).OfType<ClaudeMemoryNote>());
        }

        return notes;
    }

    /// <summary>A note's text as a note; the frontmatter's values are read as plain <c>key: value</c> lines.</summary>
    public static ClaudeMemoryNote Parse(string project, string file, string text, DateTime written)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var body = text;
        if (lines[0].TrimEnd() == Fence && Array.FindIndex(lines, 1, line => line.TrimEnd() == Fence) is var end and > 0)
        {
            foreach (var line in lines[1..end])
            {
                var colon = line.IndexOf(':');
                if (colon <= 0) continue;

                // A key under `metadata:` counts as its own: `type` may be at the top or below it.
                var key = line[..colon].Trim();
                var value = line[(colon + 1)..].Trim().Trim('"', '\'');
                if (value.Length > 0) fields.TryAdd(key, value);
            }

            body = string.Join('\n', lines[(end + 1)..]).TrimStart('\n');
        }

        var type = fields.GetValueOrDefault("type", "").ToLowerInvariant();
        return new ClaudeMemoryNote(project, ClaudeMemoryNote.Types.Contains(type) ? type : ClaudeMemoryNote.OtherType,
            fields.GetValueOrDefault("name") ?? Path.GetFileNameWithoutExtension(file),
            fields.GetValueOrDefault("description", ""), body, file, written);
    }

    private static ClaudeMemoryNote? Note(string project, FileInfo file)
    {
        try
        {
            return Parse(project, file.FullName, SharedFile.ReadAllText(file.FullName), file.LastWriteTimeUtc);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The working folder the project's newest session names; null when no session file names one.</summary>
    private static string? WorkingFolder(DirectoryInfo project)
    {
        foreach (var session in project.EnumerateFiles("*.jsonl").OrderByDescending(file => file.LastWriteTimeUtc).Take(3))
            try
            {
                foreach (var line in File.ReadLines(session.FullName).Take(CwdLines))
                    if (line.Contains("\"cwd\"", StringComparison.Ordinal) && Cwd(line) is { Length: > 0 } cwd)
                        return cwd;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Another session file may tell.
            }

        return null;
    }

    private static string? Cwd(string line)
    {
        try
        {
            using var document = JsonDocument.Parse(line);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("cwd", out var cwd) && cwd.ValueKind == JsonValueKind.String
                ? cwd.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
