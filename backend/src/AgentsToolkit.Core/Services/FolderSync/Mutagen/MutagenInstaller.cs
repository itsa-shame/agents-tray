using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using AgentsToolkit.Core.Services.FolderSync.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     Mutagen made ready on first use (decision 16): the pinned archive taken from the override folder when one is named
///     (<see cref="MutagenVariables.ArchivesOverride" />), else downloaded (going on from a part file), its SHA-256
///     checked, then its two files unpacked into the version's folder and the marker written last. Nothing else of the
///     archive is taken, and nothing outside that folder is written.
/// </summary>
/// <param name="overrideFolder">A folder holding the archive under its official name; null: the download.</param>
public sealed class MutagenInstaller(MutagenFiles files, string? overrideFolder, ILogger logger)
{
    private static readonly string[] Wanted = ["mutagen", "mutagen.exe", MutagenFiles.AgentBundleName];

    /// <summary>Installed already, or installed now.</summary>
    /// <param name="progress">The download's bytes so far and the total (not called for an override folder).</param>
    /// <exception cref="MutagenException">Download, hash or unpacking failed.</exception>
    public async Task EnsureAsync(Action<long, long?> progress, CancellationToken cancel)
    {
        if (files.IsInstalled()) return;

        var archive = files.Archive;
        string source;
        if (overrideFolder is { Length: > 0 })
        {
            source = Path.Combine(overrideFolder, archive.FileName);
            if (!File.Exists(source))
                throw new MutagenException(MutagenFailureKind.Download, $"{source} is not there ({MutagenVariables.ArchivesOverride})");
        }
        else
        {
            logger.LogInformation("mutagen: downloading {Archive}", archive.FileName);
            await MutagenDownload.DownloadAsync(MutagenRelease.DownloadUri(archive), files.PartFile, archive.Bytes,
                progress, cancel).ConfigureAwait(false);
            source = files.PartFile;
        }

        await VerifyAsync(source, source == files.PartFile, cancel).ConfigureAwait(false);
        Unpack(source);
        if (source == files.PartFile) TryDelete(files.PartFile);
        logger.LogInformation("mutagen: {Version} installed in {Folder}", MutagenRelease.Version, files.InstallDir);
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
        throw new MutagenException(MutagenFailureKind.HashMismatch,
            $"{Path.GetFileName(source)} has SHA-256 {hash}, not the pinned {files.Archive.Sha256}");
    }

    /// <summary>The two files into a fresh folder beside the version's, then that folder put in its place.</summary>
    private void Unpack(string source)
    {
        var fresh = files.InstallDir + ".new";
        try
        {
            if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
            Directory.CreateDirectory(fresh);
            using (var gzip = new GZipStream(File.OpenRead(source), CompressionMode.Decompress))
            using (var tar = new TarReader(gzip))
            {
                while (tar.GetNextEntry() is { } entry) Extract(entry, fresh);
            }

            if (!File.Exists(Path.Combine(fresh, files.Archive.Executable)) ||
                !File.Exists(Path.Combine(fresh, MutagenFiles.AgentBundleName)))
                throw new InvalidDataException("the archive lacks the CLI or its agents");

            if (Directory.Exists(files.InstallDir)) Directory.Delete(files.InstallDir, true);
            Directory.Move(fresh, files.InstallDir);
            File.WriteAllText(files.Marker, files.Archive.Sha256 + "\n");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new MutagenException(MutagenFailureKind.Install, $"{files.InstallDir}: {error.Message}", error);
        }
    }

    private static void Extract(TarEntry entry, string folder)
    {
        var name = entry.Name.StartsWith("./", StringComparison.Ordinal) ? entry.Name[2..] : entry.Name;
        if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile) || !Wanted.Contains(name))
            return;

        var target = Path.Combine(folder, name);
        entry.ExtractToFile(target, true);
        if (!OperatingSystem.IsWindows() && name != MutagenFiles.AgentBundleName)
            File.SetUnixFileMode(target, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                                         UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                                         UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
    }

    private void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(error, "mutagen: {File} could not be deleted", file);
        }
    }
}
