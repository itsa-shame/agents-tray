using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>
///     Reads the running store over its read-only JSON API (<c>/api/v1</c>, served since the tray starts it with
///     <c>--enable-api</c>; docs/memory-browser/PLAN.md) with the root token of its data folder. What writes is
///     <see cref="MemoryPageEditor" />, over the same connection.
/// </summary>
/// <param name="address">The store's loopback address (<see cref="MemoryHealth.Url" />).</param>
/// <param name="handler">What answers the requests, for tests; null: the network.</param>
public sealed class MemoryStoreReader : IDisposable
{
    /// <summary>How many versions of a page are listed at most.</summary>
    public const int MaxVersions = 200;

    private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(20);

    private readonly HttpClient _client;

    /// <exception cref="MemoryException">The store's token cannot be read.</exception>
    public MemoryStoreReader(string address, string dataDir, HttpMessageHandler? handler = null)
    {
        _client = handler is null ? new HttpClient() : new HttpClient(handler);
        _client.BaseAddress = new Uri(address);
        _client.Timeout = AnswerLimit;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(dataDir));
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    /// <summary>Every page of every project.</summary>
    /// <exception cref="MemoryException">The store does not answer, or not as this reads.</exception>
    public async Task<IReadOnlyList<StorePath>> PathsAsync(CancellationToken cancel)
    {
        var projects = await GetAsync("/api/v1/projects", cancel).ConfigureAwait(false);
        var paths = new List<StorePath>();
        foreach (var project in Items(projects).Where(project => Number(project, "page_count") > 0))
        {
            var (workspace, name) = (Text(project, "workspace_name"), Text(project, "project_name"));
            if (workspace is null || name is null) continue;

            var pages = await GetAsync($"{Scope(workspace, name)}/pages", cancel).ConfigureAwait(false);
            paths.AddRange(Items(pages).Select(page => Text(page, "path")).OfType<string>()
                .Select(path => new StorePath(workspace, name, path)));
        }

        return paths;
    }

    /// <summary>The page with its text; null when it is there no more.</summary>
    /// <exception cref="MemoryException">The store does not answer, or not as this reads.</exception>
    public async Task<StorePage?> PageAsync(StorePath place, CancellationToken cancel)
    {
        if (await GetAsync($"{Scope(place.Workspace, place.Project)}/pages/{Escaped(place.Path)}", cancel)
                .ConfigureAwait(false) is not JsonObject page)
            return null;

        var updated = Time(page, "updated_at");
        var front = page["frontmatter"] as JsonObject;
        return new StorePage(place, Text(page, "id") ?? "", Text(page, "title") ?? place.Path, Text(page, "kind") ?? "",
            Text(page, "created_at") is null ? updated : Time(page, "created_at"), updated,
            Text(page, "body_markdown") ?? "", Text(front, "agent"), Text(front, "session_id"), Author(page),
            Metadata(front, page));
    }

    /// <summary>The page's versions, newest first (<see cref="MaxVersions" /> at most); empty when it is there no more.</summary>
    /// <exception cref="MemoryException">The store does not answer, or not as this reads.</exception>
    public async Task<IReadOnlyList<StoreVersion>> VersionsAsync(StorePath place, CancellationToken cancel)
    {
        var history = await GetAsync($"{HistoryOf(place)}?limit={MaxVersions}", cancel).ConfigureAwait(false);
        return Items(history?["versions"]).Select(version => new StoreVersion(Text(version, "id") ?? "",
            Time(version, "created_at"), Number(version, "body_chars"), Author(version))).ToList();
    }

    /// <summary>What changed in the page's text from one version to another.</summary>
    /// <exception cref="MemoryException">The store does not answer, or not as this reads.</exception>
    public async Task<IReadOnlyList<MemoryDiffLine>> DiffAsync(StorePath place, string from, string to,
        CancellationToken cancel)
    {
        var history = await GetAsync(
            $"{HistoryOf(place)}?limit=1&from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}", cancel)
            .ConfigureAwait(false);
        var lines = new List<MemoryDiffLine>();
        foreach (var hunk in Items(history?["diff"]?["hunks"]))
        {
            if (lines.Count > 0) lines.Add(new MemoryDiffLine(MemoryDiffLineKind.Gap, ""));
            lines.AddRange(Items(hunk["lines"]).Select(line => new MemoryDiffLine(Text(line, "op") switch
            {
                "+" => MemoryDiffLineKind.Added,
                "-" => MemoryDiffLineKind.Removed,
                _ => MemoryDiffLineKind.Context
            }, Text(line, "text") ?? "")));
        }

        return lines;
    }

    /// <summary>A JSON-RPC message to the store; its answer.</summary>
    /// <exception cref="MemoryException">The store does not answer, or not as this reads.</exception>
    internal async Task<JsonNode> PostAsync(string path, string json, CancellationToken cancel)
    {
        return await SendAsync(path, () =>
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path)
                { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            request.Headers.Accept.ParseAdd("application/json");
            request.Headers.Accept.ParseAdd("text/event-stream");
            return request;
        }, cancel).ConfigureAwait(false) ?? throw new MemoryException(MemoryProblem.Start, $"The store has no {path}.");
    }

    private Task<JsonNode?> GetAsync(string path, CancellationToken cancel)
    {
        return SendAsync(path, () => new HttpRequestMessage(HttpMethod.Get, path), cancel);
    }

    /// <summary>The answer's JSON; null when there is nothing at the path.</summary>
    private async Task<JsonNode?> SendAsync(string path, Func<HttpRequestMessage> make, CancellationToken cancel)
    {
        try
        {
            using var request = make();
            using var response = await _client.SendAsync(request, cancel).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;

            if (!response.IsSuccessStatusCode)
                throw new MemoryException(MemoryProblem.Start,
                    $"The store answered {(int)response.StatusCode} to {path.Split('?')[0]}.");

            await using var body = await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false);
            return await JsonNode.ParseAsync(body, cancellationToken: cancel).ConfigureAwait(false);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException or IOException ||
                                      (error is TaskCanceledException && !cancel.IsCancellationRequested))
        {
            throw new MemoryException(MemoryProblem.Start, $"The store does not answer: {error.Message}", error);
        }
    }

    /// <summary>The root token, which the store's <c>init</c> wrote.</summary>
    private static string Token(string dataDir)
    {
        try
        {
            return SharedFile.ReadAllText(Path.Combine(dataDir, "auth-tokens", "default")).Trim();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new MemoryException(MemoryProblem.Setup, $"The store's token cannot be read: {error.Message}", error);
        }
    }

    private static string Scope(string workspace, string project)
    {
        return $"/api/v1/workspaces/{Uri.EscapeDataString(workspace)}/projects/{Uri.EscapeDataString(project)}";
    }

    private static string HistoryOf(StorePath place)
    {
        return $"{Scope(place.Workspace, place.Project)}/history/{Escaped(place.Path)}";
    }

    /// <summary>A page's path with its parts escaped and its slashes kept.</summary>
    private static string Escaped(string path)
    {
        return string.Join('/', path.Split('/').Select(Uri.EscapeDataString));
    }

    private static IEnumerable<JsonObject> Items(JsonNode? node)
    {
        return node is JsonArray items ? items.OfType<JsonObject>() : [];
    }

    /// <summary>The frontmatter with the pin, which the store tells beside it.</summary>
    private static JsonObject Metadata(JsonObject? front, JsonObject page)
    {
        var metadata = front?.DeepClone().AsObject() ?? [];
        if (page["pinned"] is { } pinned) metadata["pinned"] = pinned.DeepClone();
        return metadata;
    }

    private static string? Author(JsonObject item)
    {
        return Text(item["author"] as JsonObject, "username");
    }

    private static string? Text(JsonObject? item, string key)
    {
        return item?[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }

    private static int Number(JsonObject item, string key)
    {
        return item[key] is JsonValue value && value.TryGetValue<int>(out var number) ? number : 0;
    }

    private static DateTimeOffset Time(JsonObject item, string key)
    {
        return DateTimeOffset.TryParse(Text(item, key), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal,
            out var time)
            ? time
            : DateTimeOffset.UnixEpoch;
    }
}
