namespace AgentsToolkit.Core.Services.Installations.Feeds;

/// <summary>Fetches a public URL as text; throws on a network error or an unsuccessful status.</summary>
public interface IHttpText
{
    Task<string> GetAsync(Uri uri, IReadOnlyDictionary<string, string> headers, CancellationToken cancel);
}