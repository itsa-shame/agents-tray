using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Installations.Feeds;

/// <summary>
///     The version feeds while OpenSSL is missing (<see cref="OpenSsl" />): every download is refused with a
///     <see cref="MissingLibraryException" />, where HTTPS would abort the process.
/// </summary>
public sealed class RefusingHttpText(string reason) : IHttpText
{
    public Task<string> GetAsync(Uri uri, IReadOnlyDictionary<string, string> headers, CancellationToken cancel)
    {
        return Task.FromException<string>(new MissingLibraryException(reason));
    }
}
