using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Clients.Hub;

namespace AgentsToolkit.Sandbox.Clients.Net;

/// <summary>
///     The internet as an emulator sees it: every URL the real agent calls (<c>https://api.anthropic.com/v1/messages</c>)
///     goes to the hub under its own host and path (<c>&lt;hub&gt;net/api.anthropic.com/v1/messages</c>), so the hub
///     answers as the backend would and records what was sent. Where the real agent lets a setting point it at another
///     base (ANTHROPIC_BASE_URL, Codex's chatgpt_base_url, OPENAI_BASE_URL), that base is used as given, as the agent
///     would. Without a hub nothing is sent.
/// </summary>
public sealed class Cloud : IDisposable
{
    public bool Online => _hub is not null;

    public const string NetPrefix = "net/";

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(60);
    private readonly HttpClient _client = new() { Timeout = RequestTimeout };
    private readonly Uri? _hub;

    public Cloud(Uri? hub)
    {
        _hub = hub;
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public static Cloud FromEnvironment()
    {
        var value = Environment.GetEnvironmentVariable(HubClient.HubVariable);
        return new Cloud(Uri.TryCreate(value, UriKind.Absolute, out var uri) ? uri : null);
    }

    /// <summary>Where a request for <paramref name="original" /> goes: the hub's copy of its host and path; null offline.</summary>
    public Uri? Map(string original)
    {
        if (_hub is null) return null;

        var uri = new Uri(original);
        return new Uri(_hub, NetPrefix + uri.Host + uri.PathAndQuery);
    }

    /// <summary>
    ///     A call on a base the agent lets one override: <paramref name="overrideBase" /> + <paramref name="path" /> when
    ///     set, else the default base mapped to the hub.
    /// </summary>
    public Uri? MapBase(string? overrideBase, string defaultBase, string path)
    {
        if (!string.IsNullOrWhiteSpace(overrideBase) && Uri.TryCreate(overrideBase.TrimEnd('/') + path, UriKind.Absolute,
                out var overridden))
            return overridden;

        return Map(defaultBase.TrimEnd('/') + path);
    }

    public async Task<HttpResponseMessage?> PostJsonAsync(Uri? url, JsonNode body,
        IReadOnlyDictionary<string, string>? headers = null, string mediaType = "application/json")
    {
        if (url is null) return null;

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, mediaType)
        };
        Add(request, headers);
        return await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    }

    /// <summary>A form post (<c>application/x-www-form-urlencoded</c>), as OAuth token endpoints take it.</summary>
    public async Task<HttpResponseMessage?> PostFormAsync(Uri? url, IReadOnlyDictionary<string, string> fields,
        IReadOnlyDictionary<string, string>? headers = null)
    {
        if (url is null) return null;

        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(fields) };
        Add(request, headers);
        return await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    }

    public async Task<HttpResponseMessage?> GetAsync(Uri? url, IReadOnlyDictionary<string, string>? headers = null)
    {
        if (url is null) return null;

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        Add(request, headers);
        return await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    }

    /// <summary>A server-sent event stream: each event's name and its data as JSON (non-JSON data is skipped).</summary>
    public static async IAsyncEnumerable<(string Event, JsonNode Data)> ReadEventsAsync(HttpResponseMessage response,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var name = "message";
        var data = new StringBuilder();
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                if (data.Length > 0 && TryParse(data.ToString()) is { } json) yield return (name, json);

                name = "message";
                data.Clear();
                continue;
            }

            if (line.StartsWith("event:", StringComparison.Ordinal)) name = line[6..].Trim();
            else if (line.StartsWith("data:", StringComparison.Ordinal)) data.Append(line[5..].TrimStart());
        }

        if (data.Length > 0 && TryParse(data.ToString()) is { } last) yield return (name, last);
    }

    /// <summary>A header's value, or null.</summary>
    public static string? Header(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;
    }

    /// <summary>The program's own headers; its user agent where it names one, else the emulator's.</summary>
    private static void Add(HttpRequestMessage request, IReadOnlyDictionary<string, string>? headers)
    {
        headers ??= new Dictionary<string, string>();
        if (!headers.Keys.Any(name => name.Equals("user-agent", StringComparison.OrdinalIgnoreCase)))
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("sandbox-emulator", "1"));
        foreach (var (name, value) in headers) request.Headers.TryAddWithoutValidation(name, value);
    }

    private static JsonNode? TryParse(string text)
    {
        try
        {
            return JsonNode.Parse(text);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
