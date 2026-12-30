using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.FolderSync.Models;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     Mutagen's archive downloaded into a part file that a later try goes on from (<see cref="PartFileDownload" />);
///     what stops it is a <see cref="MutagenFailureKind.Download" /> failure.
/// </summary>
public static class MutagenDownload
{
    /// <param name="progress">Bytes in the part file so far, and the total.</param>
    /// <exception cref="MutagenException"><see cref="MutagenFailureKind.Download" />: a network error or a refusal.</exception>
    public static async Task DownloadAsync(Uri uri, string partFile, long expected, Action<long, long?> progress,
        CancellationToken cancel)
    {
        try
        {
            await PartFileDownload.DownloadAsync(uri, partFile, expected, progress, cancel).ConfigureAwait(false);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException &&
                                      !cancel.IsCancellationRequested)
        {
            throw new MutagenException(MutagenFailureKind.Download, $"{uri}: {error.Message}", error);
        }
    }
}
