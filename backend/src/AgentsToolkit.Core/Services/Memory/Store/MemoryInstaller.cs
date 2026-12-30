using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Memory;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>
///     The store's build made ready when shared memory is first enabled (docs/shared-memory/PLAN.md, decision 2): the
///     pinned archive taken from the override folder when one is named (<see cref="MemoryVariables.ArchivesOverride" />),
///     else downloaded (going on from a part file), its SHA-256 checked, then unpacked whole into the version's folder
///     and the marker written last. Only plain files inside that folder are written: a link, or a path that leaves the
///     folder, is skipped.
/// </summary>
/// <param name="overrideFolder">A folder holding the archive under its release name; null: the download.</param>
public sealed class MemoryInstaller(MemoryFiles files, string? overrideFolder, ILogger logger)
{
    private const UnixFileMode Executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                                            UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                                            UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    /// <summary>Installed already, or installed now.</summary>
    /// <param name="progress">The download's bytes so far and the total (not called for an override folder).</param>
    /// <exception cref="MemoryException">Download, hash or unpacking failed.</exception>
    public async Task EnsureAsync(Action<long, long?> progress, CancellationToken cancel)
    {
        if (files.IsInstalled()) return;

        var archive = files.Archive;
        string source;
        if (overrideFolder is { Length: > 0 })
        {
            source = Path.Combine(overrideFolder, archive.FileName);
            if (!File.Exists(source))
                throw new MemoryException(MemoryProblem.Download,
                    $"{source} is not there ({MemoryVariables.ArchivesOverride})");
        }
        else
        {
            logger.LogInformation("memory: downloading {Archive}", archive.FileName);
            await DownloadAsync(archive, progress, cancel).ConfigureAwait(false);
            source = files.PartFile;
        }

        await VerifyAsync(source, source == files.PartFile, cancel).ConfigureAwait(false);
        Unpack(source);
        if (source == files.PartFile) TryDelete(files.PartFile);
        logger.LogInformation("memory: {Version} installed in {Folder}", MemoryRelease.Version, files.InstallDir);
    }

    private async Task DownloadAsync(MemoryArchive archive, Action<long, long?> progress, CancellationToken cancel)
    {
        var uri = MemoryRelease.DownloadUri(archive);
        try
        {
            await PartFileDownload.DownloadAsync(uri, files.PartFile, archive.Bytes, progress, cancel)
                .ConfigureAwait(false);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException &&
                                      !cancel.IsCancellationRequested)
        {
            throw new MemoryException(MemoryProblem.Download, $"{uri}: {error.Message}", error);
        }
    }

    private async Task VerifyAsync(string source, bool downloaded, CancellationToken cancel)
    {
        string hash;
        await using (var stream = File.OpenRead(source))
        {
            hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancel).ConfigureAwait(false));
        }

        if (hash == files.Archive.Sha256) return;

        if (downloaded) TryDelete(source);
        throw new MemoryException(MemoryProblem.HashMismatch,
            $"{Path.GetFileName(source)} has SHA-256 {hash}, not the pinned {files.Archive.Sha256}");
    }

    /// <summary>The archive into a fresh folder beside the version's, then that folder put in its place.</summary>
    private void Unpack(string source)
    {
        var fresh = files.InstallDir + ".new";
        try
        {
            if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
            Directory.CreateDirectory(fresh);
            if (files.Archive.IsZip)
                UnpackZip(source, fresh);
            else
                UnpackTar(source, fresh);

            var program = Path.Combine(fresh, files.Archive.Executable);
            if (!File.Exists(program)) throw new InvalidDataException("the archive lacks the store's program");

            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(program, Executable);
            if (Directory.Exists(files.InstallDir)) Directory.Delete(files.InstallDir, true);
            Directory.Move(fresh, files.InstallDir);
            File.WriteAllText(files.Marker, files.Archive.Sha256 + "\n");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new MemoryException(MemoryProblem.Install, $"{files.InstallDir}: {error.Message}", error);
        }
    }

    private void UnpackZip(string source, string folder)
    {
        using var zip = ZipFile.OpenRead(source);
        foreach (var entry in zip.Entries)
        {
            // A folder's own entry ends with a separator and has no name.
            if (entry.Name.Length == 0 || Target(folder, entry.FullName) is not { } target) continue;

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target, true);
        }
    }

    private void UnpackTar(string source, string folder)
    {
        using var gzip = new GZipStream(File.OpenRead(source), CompressionMode.Decompress);
        using var tar = new TarReader(gzip);
        while (tar.GetNextEntry() is { } entry)
        {
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile) ||
                Target(folder, entry.Name) is not { } target)
                continue;

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target, true);
        }
    }

    /// <summary>Where an entry goes; null (and a warning) for a name that would leave the folder.</summary>
    private string? Target(string folder, string name)
    {
        var relative = name.StartsWith("./", StringComparison.Ordinal) ? name[2..] : name;
        var target = Path.GetFullPath(Path.Combine(folder, relative));
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        if (relative.Length > 0 && !Path.IsPathRooted(relative) && target.StartsWith(root, StringComparison.Ordinal))
            return target;

        logger.LogWarning("memory: the archive's entry {Entry} is not unpacked", name);
        return null;
    }

    private void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "memory: {File} could not be deleted", file);
        }
    }
}
