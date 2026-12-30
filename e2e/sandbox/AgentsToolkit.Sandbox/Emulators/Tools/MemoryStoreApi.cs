using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     The stand-in store's JSON API (<c>/api/v1</c>), the part of ai-memory's the tray's memory browser reads:
///     the projects, a project's pages, a page and its history, all from the files the stand-in keeps
///     (<see cref="MemoryStoreEmulator.PageFile" />). A page has one version, written when its file was; the memory browser's save
///     replaces it (<see cref="Write" />).
/// </summary>
public static class MemoryStoreApi
{
    private const string Root = "/api/v1/";

    /// <summary>The answer to a path (without the query); null: there is nothing there.</summary>
    public static string? Answer(string dataDir, string path)
    {
        if (!path.StartsWith(Root, StringComparison.Ordinal)) return null;

        return path[Root.Length..].Split('/').Select(Uri.UnescapeDataString).ToArray() switch
        {
            ["projects"] => Projects(dataDir),
            ["workspaces", var workspace, "projects", var project, "pages"] => Pages(dataDir, workspace, project),
            ["workspaces", var workspace, "projects", var project, "pages", .. var page] =>
                Page(dataDir, workspace, project, string.Join('/', page))?.ToJsonString(),
            ["workspaces", var workspace, "projects", var project, "history", .. var page] =>
                History(dataDir, workspace, project, string.Join('/', page)),
            _ => null
        };
    }

    /// <summary>
    ///     A call of <c>memory_write_pages_batch</c> with one page that is there: its text replaced when the version
    ///     named is the present one, refused as the store refuses it otherwise.
    /// </summary>
    public static string Write(string dataDir, string message)
    {
        var arguments = JsonNode.Parse(message)!["params"]!["arguments"]!;
        var page = arguments["pages"]![0]!;
        var (workspace, project, path) = (arguments["workspace"]!.GetValue<string>(),
            arguments["project"]!.GetValue<string>(), page["path"]!.GetValue<string>());
        if (Page(dataDir, workspace, project, path) is not { } present ||
            present["id"]!.GetValue<string>() != page["expected_page_id"]!.GetValue<string>())
            return """{"jsonrpc":"2.0","id":1,"error":{"code":-32600,"message":"batch precondition failed","data":{"reason":"precondition_failed"}}}""";

        var file = MemoryStoreEmulator.PageFile(dataDir, workspace, project, path);
        var head = File.ReadAllText(file).Split("---\n", 3);
        File.WriteAllText(file, $"---\n{head[1]}---\n\n{page["body"]!.GetValue<string>()}");
        var answer = new JsonObject
        {
            ["pages"] = new JsonArray(new JsonObject { ["page_id"] = VersionId(file, path) })
        };
        return new JsonObject
        {
            ["jsonrpc"] = "2.0", ["id"] = 1,
            ["result"] = new JsonObject
                { ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = answer.ToJsonString() }) }
        }.ToJsonString();
    }

    private static string Projects(string dataDir)
    {
        var wiki = new DirectoryInfo(Path.Combine(dataDir, "wiki"));
        var projects = wiki.Exists
            ? wiki.EnumerateDirectories().SelectMany(workspace => workspace.EnumerateDirectories().Select(project =>
                (JsonNode)new JsonObject
                {
                    ["workspace_name"] = workspace.Name, ["project_name"] = project.Name,
                    ["page_count"] = project.EnumerateFiles("*.md", SearchOption.AllDirectories).Count()
                }))
            : [];
        return new JsonArray([.. projects]).ToJsonString();
    }

    private static string? Pages(string dataDir, string workspace, string project)
    {
        var folder = Path.Combine(dataDir, "wiki", workspace, project);
        return Directory.Exists(folder)
            ? new JsonArray([
                .. Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
                    .Select(file => (JsonNode)new JsonObject
                        { ["path"] = Path.GetRelativePath(folder, file).Replace('\\', '/') })
            ]).ToJsonString()
            : null;
    }

    private static JsonObject? Page(string dataDir, string workspace, string project, string page)
    {
        if (page.Split('/').Contains("..")) return null;

        var file = MemoryStoreEmulator.PageFile(dataDir, workspace, project, page);
        if (!File.Exists(file)) return null;

        // As MemoryStoreEmulator.PageText wrote it: the frontmatter between two "---" lines, an empty line, the body.
        var parts = File.ReadAllText(file).Split("---\n", 3);
        var front = new JsonObject();
        foreach (var line in parts.Length == 3 ? parts[1].Split('\n') : [])
            if (line.Split(": ", 2) is [var key, var value])
                front[key] = value;
        var written = Written(file);
        return new JsonObject
        {
            ["id"] = VersionId(file, page), ["path"] = page, ["title"] = front["title"]?.GetValue<string>() ?? page,
            ["kind"] = front["kind"]?.GetValue<string>(), ["created_at"] = written, ["updated_at"] = written,
            ["frontmatter"] = front, ["body_markdown"] = parts[^1].TrimStart('\n')
        };
    }

    private static string? History(string dataDir, string workspace, string project, string page)
    {
        return Page(dataDir, workspace, project, page) is { } present
            ? new JsonObject
            {
                ["total"] = 1,
                ["versions"] = new JsonArray(new JsonObject
                {
                    ["id"] = present["id"]!.GetValue<string>(), ["created_at"] = present["created_at"]!.GetValue<string>(),
                    ["body_chars"] = present["body_markdown"]!.GetValue<string>().Length
                })
            }.ToJsonString(JsonSerializerOptions.Default)
            : null;
    }

    /// <summary>Another one after every write.</summary>
    private static string VersionId(string file, string page)
    {
        return $"{page}@{File.GetLastWriteTimeUtc(file).Ticks.ToString(CultureInfo.InvariantCulture)}";
    }

    private static string Written(string file)
    {
        return File.GetLastWriteTimeUtc(file).ToString("O", CultureInfo.InvariantCulture);
    }
}
