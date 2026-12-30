using System.Net.Http.Headers;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Installations.Feeds;

/// <summary>
///     Plain GETs of the public feeds and downloads: a generic User-Agent (GitHub's API requires one; nothing about the
///     user is sent), a timeout, and a cap on what a feed may weigh. Every address goes through
///     <see cref="Machine.Url(Uri)" /> (a test sandbox's local stand-ins).
/// </summary>
public sealed class HttpText : IHttpText, IDisposable
{
    public const string UserAgent = "agents-toolkit";

    private const long MaxFeedBytes = 16 * 1024 * 1024;

    private readonly HttpClient _client;

    public HttpText(TimeSpan? timeout = null)
    {
        _client = new HttpClient
            { Timeout = timeout ?? TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = MaxFeedBytes };
        _client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(UserAgent, null));
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public async Task<string> GetAsync(Uri uri, IReadOnlyDictionary<string, string> headers, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Machine.Current.Url(uri));
        foreach (var (name, value) in headers) request.Headers.TryAddWithoutValidation(name, value);

        using var response = await _client.SendAsync(request, cancel);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancel);
    }

    /// <summary>Downloads to a file, reporting the bytes so far; throws on a network error or an unsuccessful status.</summary>
    public static async Task DownloadAsync(Uri uri, string file, Action<long, long?> progress, CancellationToken cancel)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(UserAgent, null));
        using var response = await client.GetAsync(Machine.Current.Url(uri), HttpCompletionOption.ResponseHeadersRead,
            cancel);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength;
        await using var input = await response.Content.ReadAsStreamAsync(cancel);
        await using var output = File.Create(file);
        var buffer = new byte[1 << 16];
        long done = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, cancel)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), cancel);
            done += read;
            progress(done, total);
        }
    }
}