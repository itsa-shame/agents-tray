using System.Net;
using System.Text;
using AgentsToolkit.Core.Services.Memory.Browse;

namespace AgentsToolkit.Core.Tests.Services.Memory.Browse;

/// <summary>The store's JSON API played in memory, in the shape ai-memory 3.7.5 answers: an answer per path and query.</summary>
internal sealed class FakeStore : HttpMessageHandler
{
    public const string Token = "0011aabb";

    private const string Home = "/api/v1/workspaces/default/projects/acme-site";

    /// <summary>What was asked, in order.</summary>
    public List<string> Asked { get; } = [];

    /// <summary>The bodies of what was posted.</summary>
    public List<string> Posted { get; } = [];

    /// <summary>The answers by path and query; anything else is 404.</summary>
    public Dictionary<string, string> Answers { get; } = new(StringComparer.Ordinal)
    {
        ["/api/v1/projects"] = """
            [{"workspace_name":"default","project_name":"acme-site","page_count":4},
             {"workspace_name":"default","project_name":"empty","page_count":0}]
            """,
        [Home + "/pages"] = """
            [{"path":"facts/ports.md"},{"path":"sessions/11111111-2222-4333-8444-555555555555.md"},
             {"path":"imported/claude/release-steps.md"},{"path":"_lint/report.md"},{"path":"gone.md"}]
            """,
        [Home + "/pages/facts/ports.md"] = Page("v2", "Порты стенда", "fact", "2026-12-20T10:00:00Z", "2026-12-21T09:30:00Z",
            "The site listens on 8080.\\n\\nСтенд отвечает на 9090.", author: "agents-tray-build"),
        [Home + "/pages/sessions/11111111-2222-4333-8444-555555555555.md"] = Page("s1", "Fix the login", "session",
            "2026-12-19T10:00:00Z", "2026-12-19T10:00:00Z", "## Prompts",
            "\"agent\":\"codex\",\"session_id\":\"11111111-2222-4333-8444-555555555555\""),
        [Home + "/pages/imported/claude/release-steps.md"] = Page("i1", "release-steps", "rule", "2026-12-18T10:00:00Z",
            "2026-12-18T10:00:00Z", "Tag, then push.",
            "\"title\":\"release-steps\",\"kind\":\"rule\",\"tags\":[\"claude-memory\",\"feedback\"],\"tier\":\"semantic\"," +
            "\"generated\":{\"by\":\"process:ai-memory/3.7.5\"}"),
        [Home + "/pages/_lint/report.md"] = Page("l1", "Lint report", "lint-report", "2026-12-17T10:00:00Z",
            "2026-12-17T10:00:00Z", "No findings."),
        [$"{Home}/history/facts/ports.md?limit={MemoryStoreReader.MaxVersions}"] = """
            {"total":2,"versions":[
              {"id":"v2","created_at":"2026-12-21T09:30:00Z","body_chars":52,"author":{"username":"agents-tray-build"}},
              {"id":"v1","created_at":"2026-12-20T10:00:00Z","body_chars":25}]}
            """,
        [Home + "/history/facts/ports.md?limit=1&from=v1&to=v2"] = """
            {"diff":{"status":"changed","hunks":[
              {"lines":[{"op":" ","text":"The site"},{"op":"-","text":"old"},{"op":"+","text":"new"}]},
              {"lines":[{"op":"+","text":"last"}]}]}}
            """
    };

    public static StorePath Ports { get; } = new("default", "acme-site", "facts/ports.md");

    /// <summary>A reader over this store, its token in a data folder under <paramref name="temp" />.</summary>
    public MemoryStoreReader Reader(TempDir temp)
    {
        Directory.CreateDirectory(temp.Combine("data", "auth-tokens"));
        File.WriteAllText(temp.Combine("data", "auth-tokens", "default"), Token + "\n");
        return new MemoryStoreReader("http://127.0.0.1:49374", temp.Combine("data"), this);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Content is { } content) Posted.Add(await content.ReadAsStringAsync(cancellationToken));

        var path = Uri.UnescapeDataString(request.RequestUri!.PathAndQuery);
        lock (Asked)
        {
            Asked.Add(path);
        }

        if (request.Headers.Authorization?.ToString() != "Bearer " + Token)
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);

        return Answers.TryGetValue(path, out var answer)
            ? new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent(answer, Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private static string Page(string id, string title, string kind, string created, string updated, string body,
        string front = "\"tier\":\"semantic\"", string? author = null)
    {
        return $$"""
            {"id":"{{id}}","title":"{{title}}","kind":"{{kind}}","created_at":"{{created}}","updated_at":"{{updated}}",
             "frontmatter":{ {{front}} },"body_markdown":"{{body}}"{{(author is null ? "" : $",\"author\":{{\"username\":\"{author}\"}}")}}}
            """;
    }
}
