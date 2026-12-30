using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>
///     Saves a page's text edited in the memory browser (docs/memory-browser/PLAN.md) through the store's own tool
///     <c>memory_write_pages_batch</c>, the one write that names the version it replaces: a page an agent changed
///     meanwhile is refused by the store and stays. The tool writes a page whole, so what the page carries besides its
///     text (title, kind, tags, tier…) is sent back with it; a page whose title is its first heading keeps following it.
/// </summary>
public sealed class MemoryPageEditor(MemoryStoreReader reader)
{
    private const string Tool = "memory_write_pages_batch";
    private const string PreconditionFailed = "precondition_failed";

    /// <summary>What the tool takes of a page's frontmatter, by the same names (ai-memory 3.7.5).</summary>
    private static readonly string[] Kept =
    [
        "title", "kind", "tags", "tier", "pinned", "entities", "abstract", "relations", "applies_to", "enforced_by",
        "source_files", "expires_at"
    ];

    /// <summary>
    ///     Whether a person may edit the page. The store's own reports are written anew every day. A session's summary is
    ///     written anew only when the session goes on, and the edit stays in the page's versions then.
    /// </summary>
    public static bool MayEdit(StorePage page)
    {
        return page.Place.Path.Split('/')[0] is not "_lint";
    }

    /// <summary>The text written over the version it was made from.</summary>
    /// <returns>The new version's id; null when the page was changed or removed since, and nothing was written.</returns>
    /// <exception cref="MemoryException">The page may not be edited, or the store refused or does not answer.</exception>
    public async Task<string?> SaveAsync(StorePath place, string versionId, string body, CancellationToken cancel)
    {
        if (await reader.PageAsync(place, cancel).ConfigureAwait(false) is not { } page || page.VersionId != versionId)
            return null;

        if (!MayEdit(page))
            throw new MemoryException(MemoryProblem.Setup, "The store writes this page itself: it cannot be edited.");

        var answer = await reader.PostAsync("/mcp", Call(page, body), cancel).ConfigureAwait(false);
        if (answer["error"] is JsonObject error)
            return Text(error["data"]?["reason"]) == PreconditionFailed
                ? null
                : throw Refused(Text(error["message"]));

        var text = Text(answer["result"]?["content"]?[0]?["text"]) ?? "";
        return Written(text) ?? throw Refused(text);
    }

    private static string Call(StorePage page, string body)
    {
        var entry = new JsonObject
        {
            ["path"] = page.Place.Path, ["body"] = body, ["expected_page_id"] = page.VersionId
        };
        foreach (var key in Kept)
            if (page.Metadata[key] is { } value)
                entry[key] = value.DeepClone();
        // A session's summary names its kind only beside the frontmatter; without it the page would become a note.
        if (page.SessionId is not null && entry["kind"] is null) entry["kind"] = page.Kind;
        return new JsonObject
        {
            ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call",
            ["params"] = new JsonObject
            {
                ["name"] = Tool,
                ["arguments"] = new JsonObject
                {
                    ["workspace"] = page.Place.Workspace, ["project"] = page.Place.Project,
                    ["pages"] = new JsonArray(entry)
                }
            }
        }.ToJsonString();
    }

    /// <summary>The version's id in the tool's answer; null when it is a refusal in words.</summary>
    private static string? Written(string text)
    {
        try
        {
            return Text(JsonNode.Parse(text)?["pages"]?[0]?["page_id"]);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static MemoryException Refused(string? reason)
    {
        return new MemoryException(MemoryProblem.Setup, $"The store did not take the page: {reason ?? "no reason given"}");
    }

    private static string? Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
