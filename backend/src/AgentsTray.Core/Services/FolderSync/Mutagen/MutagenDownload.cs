using System.Net;
using System.Net.Http.Headers;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.FolderSync.Models;
using AgentsTray.Core.Services.Installations.Feeds;

namespace AgentsTray.Core.Services.FolderSync.Mutagen;

/// <summary>
///     Mutagen's archive downloaded into a part file that a later try goes on from (an HTTP range from its end; a server
///     that ignores the range sends the whole again). The address goes through <see cref="Machine.Url(Uri)" /> (a test
///     sandbox's stand-ins), the system's proxy settings apply (HttpClient's default), the User-Agent is the tray's
///     generic one. A transfer that stalls for a minute is given up; what came stays for the next try.
/// </summary>
public static class MutagenDownload
{
    private static readonly TimeSpan StallLimit = TimeSpan.FromMinutes(1);

    /// <param name="progress">Bytes in the part file so far, and the total.</param>
    /// <exception cref="MutagenException"><see cref="MutagenFailureKind.Download" />: a network error or a refusal.</exception>
    public static async Task DownloadAsync(Uri uri, string partFile, long expected, Action<long, long?> progress,
        CancellationToken cancel)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(partFile)!);
        var have = File.Exists(partFile) ? new FileInfo(partFile).Length : 0;
        if (have > expected)
        {
            File.Delete(partFile);
            have = 0;
        }

        if (have == expected) return;

        try
        {
            await TransferAsync(uri, partFile, have, expected, progress, cancel).ConfigureAwait(false);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException &&
                                      !cancel.IsCancellationRequested)
        {
            throw new MutagenException(MutagenFailureKind.Download, $"{uri}: {error.Message}", error);
        }
    }

    private static async Task TransferAsync(Uri uri, string partFile, long have, long expected,
        Action<long, long?> progress, CancellationToken cancel)
    {
        using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(HttpText.UserAgent, null));
        using var request = new HttpRequestMessage(HttpMethod.Get, Machine.Current.Url(uri));
        if (have > 0) request.Headers.Range = new RangeHeaderValue(have, null);

        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stall.CancelAfter(StallLimit);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stall.Token)
            .ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            File.Delete(partFile);
            throw new HttpRequestException("the server refused to continue the download; it starts again next time");
        }

        response.EnsureSuccessStatusCode();
        var resume = response.StatusCode == HttpStatusCode.PartialContent;
        var done = resume ? have : 0;
        await using var output = new FileStream(partFile, resume ? FileMode.Append : FileMode.Create, FileAccess.Write);
        await using var input = await response.Content.ReadAsStreamAsync(stall.Token).ConfigureAwait(false);
        var buffer = new byte[1 << 16];
        int read;
        while ((read = await input.ReadAsync(buffer, stall.Token).ConfigureAwait(false)) > 0)
        {
            stall.CancelAfter(StallLimit);
            await output.WriteAsync(buffer.AsMemory(0, read), cancel).ConfigureAwait(false);
            done += read;
            if (done > expected) throw new IOException($"the download is longer than the {expected} bytes expected");

            progress(done, expected);
        }
    }
}
