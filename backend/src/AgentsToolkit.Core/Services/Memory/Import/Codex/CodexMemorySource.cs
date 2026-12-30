using System.Globalization;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Import.Codex;

/// <summary>
///     Codex's own memories read from its home (docs/shared-memory/PLAN.md, stage M7): the files its memory feature
///     generates under <c>memories/</c> (<c>memories_v2/</c> for a newer profile; both may be there, and the newer
///     file of a name counts). The handbook and the summary at the top are about no project. A session's summary in
///     <c>rollout_summaries/</c> starts with <c>key: value</c> lines (<c>thread_id</c>, <c>updated_at</c>,
///     <c>rollout_path</c>, <c>cwd</c>, <c>git_branch</c>) and an empty line, and belongs to the project of its
///     <c>cwd</c>. What Codex merges for its own next run (<c>raw_memories.md</c>, the diff of its last
///     consolidation) is not a note, and neither are the skills it writes there.
/// </summary>
public sealed class CodexMemorySource : IAgentMemorySource
{
    public string Product => "Codex";

    public IReadOnlyList<string> Types { get; } = [SummaryType, HandbookType, SessionType];

    /// <summary>What Codex puts into every session's instructions.</summary>
    private const string SummaryType = "summary";

    /// <summary>The consolidated handbook and what else lies beside it.</summary>
    private const string HandbookType = "handbook";

    /// <summary>One session's summary.</summary>
    private const string SessionType = "session";

    private const string SummaryFile = "memory_summary.md";
    private const string Sessions = "rollout_summaries";

    /// <summary>The memory's folders in Codex's home, the older layout first.</summary>
    private static readonly string[] Roots = ["memories", "memories_v2"];

    /// <summary>Files of Codex's own pipeline: its merged input, and the diff its last consolidation got.</summary>
    private static readonly string[] Working = ["raw_memories.md", "phase2_workspace_diff.md"];

    public IReadOnlyList<AgentMemoryNote> Read(string folder)
    {
        // By the file's place under its root: a file both layouts hold counts once, the one written last.
        var newest = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in Roots.Select(name => new DirectoryInfo(Path.Combine(folder, name))))
        {
            if (!root.Exists || root.LinkTarget is not null) continue;

            foreach (var file in Markdown(root).Where(file => !Working.Contains(file.Name, StringComparer.OrdinalIgnoreCase)))
                Keep(newest, file.Name, file);
            var sessions = new DirectoryInfo(Path.Combine(root.FullName, Sessions));
            if (!sessions.Exists || sessions.LinkTarget is not null) continue;

            foreach (var file in Markdown(sessions)) Keep(newest, Sessions + "/" + file.Name, file);
        }

        return newest.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => Note(pair.Key, pair.Value))
            .OfType<AgentMemoryNote>()
            .ToList();
    }

    /// <summary>A session's summary as a note: the lines before the first empty one name its folder and its time.</summary>
    public static AgentMemoryNote ParseSession(string file, string text, DateTime written)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var at = 0;
        for (; at < lines.Length && lines[at].Trim().Length > 0; at++)
        {
            var colon = lines[at].IndexOf(": ", StringComparison.Ordinal);
            // A file that starts with its text has no header: all of it is the note.
            if (colon <= 0 || lines[at][..colon].Any(char.IsWhiteSpace))
            {
                fields.Clear();
                at = 0;
                break;
            }

            fields.TryAdd(lines[at][..colon], lines[at][(colon + 2)..].Trim());
        }

        var body = fields.Count == 0 ? text : string.Join('\n', lines[Math.Min(at + 1, lines.Length)..]);
        var updated = fields.TryGetValue("updated_at", out var stamp) && DateTimeOffset.TryParse(stamp,
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed.UtcDateTime
            : written;
        var cwd = fields.GetValueOrDefault("cwd") is { Length: > 0 } named ? named : null;
        var stem = Path.GetFileNameWithoutExtension(file);
        var branch = fields.GetValueOrDefault("git_branch") is { Length: > 0 } onBranch ? $"Branch {onBranch}." : "";
        return new AgentMemoryNote(cwd, MemoryImportGroup.AllProjects, SessionType, false, stem, stem, branch, body, file,
            updated);
    }

    private static AgentMemoryNote? Note(string place, FileInfo file)
    {
        try
        {
            var text = SharedFile.ReadAllText(file.FullName);
            if (text.Trim().Length == 0) return null;
            if (place.StartsWith(Sessions + "/", StringComparison.Ordinal))
                return ParseSession(file.FullName, text, file.LastWriteTimeUtc);

            var stem = Path.GetFileNameWithoutExtension(file.Name);
            var type = file.Name.Equals(SummaryFile, StringComparison.OrdinalIgnoreCase) ? SummaryType : HandbookType;
            return new AgentMemoryNote(null, MemoryImportGroup.AllProjects, type, false, stem, stem, "", text, file.FullName,
                file.LastWriteTimeUtc);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static IEnumerable<FileInfo> Markdown(DirectoryInfo folder)
    {
        return folder.EnumerateFiles("*.md").Where(file => file.LinkTarget is null);
    }

    private static void Keep(Dictionary<string, FileInfo> newest, string place, FileInfo file)
    {
        if (!newest.TryGetValue(place, out var known) || known.LastWriteTimeUtc < file.LastWriteTimeUtc) newest[place] = file;
    }
}
