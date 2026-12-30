using System.Text;
using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Memory.Abstractions;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Import.Antigravity;

/// <summary>
///     Antigravity's knowledge items read from a <c>.gemini</c> folder (docs/shared-memory/PLAN.md, stage M7): its
///     CLI keeps no notes of its own (what <c>/learn</c> proposes goes into rules and skills), but its clients keep
///     <c>knowledge/&lt;topic&gt;/</c> in their state folders, each topic a <c>metadata.json</c> (<c>title</c>,
///     <c>summary</c>) and Markdown files under <c>artifacts/</c>. A topic is about no project. One that several
///     clients hold counts once, the one written last.
/// </summary>
public sealed class AgyMemorySource : IAgentMemorySource
{
    public string Product => "Antigravity";

    public IReadOnlyList<string> Types { get; } = [KnowledgeType];

    private const string KnowledgeType = "knowledge";
    private const string Metadata = "metadata.json";
    private const string Artifacts = "artifacts";

    /// <summary>The state folders of Antigravity's clients in <c>.gemini</c>: the CLI, the app, the IDE.</summary>
    private static readonly string[] Clients = ["antigravity-cli", "antigravity", "antigravity-ide"];

    public IReadOnlyList<AgentMemoryNote> Read(string folder)
    {
        var newest = new Dictionary<string, AgentMemoryNote>(StringComparer.OrdinalIgnoreCase);
        foreach (var knowledge in Clients.Select(client => new DirectoryInfo(Path.Combine(folder, client, "knowledge"))))
        {
            if (!knowledge.Exists || knowledge.LinkTarget is not null) continue;

            foreach (var topic in knowledge.EnumerateDirectories().Where(topic => topic.LinkTarget is null))
                if (Note(topic) is { } note && (!newest.TryGetValue(topic.Name, out var known) || known.Written < note.Written))
                    newest[topic.Name] = note;
        }

        return newest.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Value).ToList();
    }

    /// <summary>A topic's folder as a note; null when it holds no text.</summary>
    private static AgentMemoryNote? Note(DirectoryInfo topic)
    {
        try
        {
            var written = DateTime.MinValue;
            var (title, summary) = ("", "");
            var metadata = new FileInfo(Path.Combine(topic.FullName, Metadata));
            if (metadata.Exists)
            {
                (title, summary) = Describe(SharedFile.ReadAllText(metadata.FullName));
                written = metadata.LastWriteTimeUtc;
            }

            var body = new StringBuilder();
            var artifacts = new DirectoryInfo(Path.Combine(topic.FullName, Artifacts));
            if (artifacts.Exists && artifacts.LinkTarget is null)
                foreach (var file in artifacts.EnumerateFiles("*.md", SearchOption.AllDirectories)
                             .Where(file => file.LinkTarget is null)
                             .OrderBy(file => file.FullName, StringComparer.Ordinal))
                {
                    var text = SharedFile.ReadAllText(file.FullName).Replace("\r\n", "\n").Trim('\n');
                    if (text.Trim().Length == 0) continue;

                    if (body.Length > 0) body.Append("\n\n");
                    body.Append("## ").Append(Path.GetRelativePath(artifacts.FullName, file.FullName).Replace('\\', '/'))
                        .Append("\n\n").Append(text);
                    if (written < file.LastWriteTimeUtc) written = file.LastWriteTimeUtc;
                }

            if (summary.Length == 0 && body.Length == 0) return null;

            return new AgentMemoryNote(null, MemoryImportGroup.AllProjects, KnowledgeType, false, topic.Name,
                title.Length > 0 ? title : topic.Name, summary, body.ToString(), topic.FullName, written);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The title and the summary a metadata file names; empty for what it does not, or when it is not JSON.</summary>
    public static (string Title, string Summary) Describe(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? (Text(document.RootElement, "title"), Text(document.RootElement, "summary"))
                : ("", "");
        }
        catch (JsonException)
        {
            return ("", "");
        }
    }

    private static string Text(JsonElement item, string name)
    {
        return item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? (value.GetString() ?? "").Trim()
            : "";
    }
}
