using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Core.Services.Installations.Plans;

/// <summary>
///     Puts another Antigravity CLI build in place of a script install's binary, the way its own installer and updater do
///     (the binary is one file): the build is checked against its hash, the binary it replaces is kept in
///     <c>&lt;data&gt;/versions/antigravity/&lt;version&gt;/</c> (the five newest are kept) so it can come back without a
///     download,
///     and the swap works while agy runs: Windows lets a running exe be renamed (it is moved aside and deleted next time),
///     macOS and Linux replace the file by a rename in its folder.
/// </summary>
public sealed class AgyBinarySwap(string backups, HostOs os)
{
    public const int MaxBackups = 5;

    private const string OldSuffix = ".old-";

    private string FileName => os == HostOs.Windows ? "agy.exe" : "agy";

    /// <summary>The kept binary of a version, or null.</summary>
    public string? Backup(string version)
    {
        var path = Path.Combine(backups, version, FileName);
        return SemanticVersion.Parse(version) is not null && File.Exists(path) ? path : null;
    }

    /// <summary>
    ///     Replaces <paramref name="executable" /> with <paramref name="staged" /> (already checked); the current binary
    ///     is kept under <paramref name="currentVersion" /> when known.
    /// </summary>
    public void Install(string executable, string? currentVersion, string staged)
    {
        var folder = Path.GetDirectoryName(executable) ?? throw new ArgumentException("No folder.", nameof(executable));
        RemoveMovedAside(folder);
        if (currentVersion is not null && SemanticVersion.Parse(currentVersion) is not null &&
            File.Exists(executable) && Backup(currentVersion) is null)
        {
            var kept = Path.Combine(backups, currentVersion, FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
            File.Copy(executable, kept);
        }

        if (os == HostOs.Windows)
        {
            if (File.Exists(executable)) File.Move(executable, executable + OldSuffix + DateTime.UtcNow.Ticks);

            File.Copy(staged, executable);
            RemoveMovedAside(folder);
        }
        else
        {
            var next = Path.Combine(folder, $".{FileName}.new-{Environment.ProcessId}");
            File.Copy(staged, next, true);
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(next, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                                           | UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                                           UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            File.Move(next, executable, true);
        }

        Prune();
    }

    public static bool HashMatches(string file, AgyBuild build)
    {
        using var stream = File.OpenRead(file);
        var hash = build.HashKind == HashKind.Sha256 ? SHA256.HashData(stream) : SHA512.HashData(stream);
        return string.Equals(Convert.ToHexStringLower(hash), build.Hash, StringComparison.Ordinal);
    }

    /// <summary>
    ///     The entry named <paramref name="name" /> of a .tar.gz, written into <paramref name="folder" />; throws when it
    ///     is missing.
    /// </summary>
    public static string Extract(string archive, string name, string folder)
    {
        Directory.CreateDirectory(folder);
        using var input = File.OpenRead(archive);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var tar = new TarReader(gzip);
        while (tar.GetNextEntry() is { } entry)
            if (entry.EntryType is TarEntryType.RegularFile or TarEntryType.V7RegularFile &&
                entry.Name.TrimStart('.', '/') == name && entry.DataStream is { } data)
            {
                var path = Path.Combine(folder, name);
                using var output = File.Create(path);
                data.CopyTo(output);
                return path;
            }

        throw new InvalidDataException($"The archive has no '{name}'.");
    }

    private static void RemoveMovedAside(string folder)
    {
        foreach (var old in Directory.EnumerateFiles(folder, "*" + OldSuffix + "*"))
            try
            {
                File.Delete(old);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Still running: deleted on the next swap.
            }
    }

    private void Prune()
    {
        if (!Directory.Exists(backups)) return;

        var stale = Directory.EnumerateDirectories(backups)
            .Select(path => (Path: path, Version: SemanticVersion.Parse(Path.GetFileName(path))))
            .Where(entry => entry.Version is not null)
            .OrderByDescending(entry => entry.Version)
            .Skip(MaxBackups);
        foreach (var (path, _) in stale) Directory.Delete(path, true);
    }
}