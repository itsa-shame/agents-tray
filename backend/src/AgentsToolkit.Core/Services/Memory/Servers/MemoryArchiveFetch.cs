using System.Security.Cryptography;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Servers;

/// <summary>
///     A server's build of the store brought to this computer, to be uploaded from here (docs/shared-memory/PLAN.md,
///     decision 2: a server needs no access to GitHub): the pinned archive of the server's system taken from the
///     override folder when one is named, else downloaded into the store's staging folder (going on from a part file)
///     and kept there for the next server. Its SHA-256 is checked before it is handed out.
/// </summary>
/// <param name="stagingDir"><see cref="MemoryFiles.StagingDir" />.</param>
/// <param name="overrideFolder">A folder holding the archives under their release names; null: the download.</param>
public sealed class MemoryArchiveFetch(string stagingDir, string? overrideFolder)
{
    /// <summary>The archive as a file here, its hash checked.</summary>
    /// <exception cref="MemoryException">It is not there, the download failed, or its hash is not the pinned one.</exception>
    public async Task<string> EnsureAsync(MemoryArchive archive, CancellationToken cancel)
    {
        if (overrideFolder is { Length: > 0 })
        {
            var given = Path.Combine(overrideFolder, archive.FileName);
            if (!File.Exists(given))
                throw new MemoryException(MemoryProblem.Download,
                    $"{given} is not there ({MemoryVariables.ArchivesOverride})");

            await VerifyAsync(given, archive, false, cancel).ConfigureAwait(false);
            return given;
        }

        var kept = Path.Combine(stagingDir, archive.FileName);
        if (!File.Exists(kept))
        {
            var part = kept + ".part";
            var uri = MemoryRelease.DownloadUri(archive);
            try
            {
                await PartFileDownload.DownloadAsync(uri, part, archive.Bytes, (_, _) => { }, cancel)
                    .ConfigureAwait(false);
                File.Move(part, kept, true);
            }
            catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException &&
                                          !cancel.IsCancellationRequested)
            {
                throw new MemoryException(MemoryProblem.Download, $"{uri}: {error.Message}", error);
            }
        }

        await VerifyAsync(kept, archive, true, cancel).ConfigureAwait(false);
        return kept;
    }

    /// <param name="own">The file is the tray's download: a wrong one is removed, so the next try downloads again.</param>
    private static async Task VerifyAsync(string file, MemoryArchive archive, bool own, CancellationToken cancel)
    {
        string hash;
        await using (var stream = File.OpenRead(file))
        {
            hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancel).ConfigureAwait(false));
        }

        if (hash == archive.Sha256) return;

        if (own) SharedFile.TryDelete(file);
        throw new MemoryException(MemoryProblem.HashMismatch,
            $"{Path.GetFileName(file)} has SHA-256 {hash}, not the pinned {archive.Sha256}");
    }
}
