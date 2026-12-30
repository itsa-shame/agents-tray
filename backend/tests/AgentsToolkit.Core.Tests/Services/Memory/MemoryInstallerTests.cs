using System.Formats.Tar;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Memory;

/// <summary>The first enable's install from an archive (a made-up one whose hash the test pins), as a zip and as a tar.gz.</summary>
public sealed class MemoryInstallerTests
{
    private static readonly (string Name, string Text)[] Entries =
    [
        ("LICENSE", "the licence"), ("hooks/codex/stop.sh", "a hook"), ("../escape.txt", "outside")
    ];

    private static byte[] Zip(string executable)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            foreach (var (name, text) in Entries.Prepend((executable, "the store")))
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
                writer.Write(text);
            }
        }

        return buffer.ToArray();
    }

    private static byte[] TarGz(string executable)
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.Fastest, true))
        using (var tar = new TarWriter(gzip))
        {
            foreach (var (name, text) in Entries.Prepend((executable, "the store")))
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                    { DataStream = new MemoryStream(Encoding.UTF8.GetBytes(text)) });
            tar.WriteEntry(new PaxTarEntry(TarEntryType.SymbolicLink, "link") { LinkName = "/etc/passwd" });
        }

        return buffer.ToArray();
    }

    private static (MemoryFiles Files, byte[] Bytes) Made(TempDir temp, HostOs os)
    {
        var probe = MemoryRelease.For(os, Architecture.X64)!;
        var bytes = probe.IsZip ? Zip(probe.Executable) : TarGz(probe.Executable);
        var archive = probe with { Bytes = bytes.Length, Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)) };
        return (new MemoryFiles(temp.Combine("memory"), archive), bytes);
    }

    [Theory]
    [InlineData(HostOs.Windows)]
    [InlineData(HostOs.Linux)]
    public async Task The_archive_from_the_override_folder_is_checked_and_unpacked_whole_inside_the_version_folder(HostOs os)
    {
        using var temp = new TempDir();
        var (files, bytes) = Made(temp, os);
        Directory.CreateDirectory(temp.Combine("archives"));
        await File.WriteAllBytesAsync(temp.Combine("archives", files.Archive.FileName), bytes);

        await new MemoryInstaller(files, temp.Combine("archives"), NullLogger.Instance)
            .EnsureAsync((_, _) => { }, CancellationToken.None);

        Assert.True(files.IsInstalled());
        Assert.Equal("the store", await File.ReadAllTextAsync(files.Executable));
        Assert.Equal("a hook", await File.ReadAllTextAsync(Path.Combine(files.InstallDir, "hooks", "codex", "stop.sh")));
        Assert.True(File.Exists(Path.Combine(files.InstallDir, "LICENSE")));
        Assert.False(File.Exists(temp.Combine("memory", "escape.txt")));
        Assert.False(File.Exists(temp.Combine("escape.txt")));
        Assert.False(File.Exists(Path.Combine(files.InstallDir, "link")));
        if (!OperatingSystem.IsWindows())
            Assert.True((File.GetUnixFileMode(files.Executable) & UnixFileMode.UserExecute) != 0);
    }

    [Fact]
    public async Task An_installed_build_is_not_unpacked_again()
    {
        using var temp = new TempDir();
        var (files, bytes) = Made(temp, HostOs.Linux);
        Directory.CreateDirectory(temp.Combine("archives"));
        await File.WriteAllBytesAsync(temp.Combine("archives", files.Archive.FileName), bytes);
        var installer = new MemoryInstaller(files, temp.Combine("archives"), NullLogger.Instance);
        await installer.EnsureAsync((_, _) => { }, CancellationToken.None);
        await File.WriteAllTextAsync(files.Executable, "kept");
        File.Delete(temp.Combine("archives", files.Archive.FileName));

        await installer.EnsureAsync((_, _) => { }, CancellationToken.None);

        Assert.Equal("kept", await File.ReadAllTextAsync(files.Executable));
    }

    [Fact]
    public async Task Another_archive_than_the_pinned_one_is_refused()
    {
        using var temp = new TempDir();
        var (files, bytes) = Made(temp, HostOs.Linux);
        Directory.CreateDirectory(temp.Combine("archives"));
        bytes[^1] ^= 0xFF;
        await File.WriteAllBytesAsync(temp.Combine("archives", files.Archive.FileName), bytes);

        var error = await Assert.ThrowsAsync<MemoryException>(() =>
            new MemoryInstaller(files, temp.Combine("archives"), NullLogger.Instance)
                .EnsureAsync((_, _) => { }, CancellationToken.None));

        Assert.Equal(MemoryProblem.HashMismatch, error.Problem);
        Assert.False(files.IsInstalled());
    }

    [Fact]
    public async Task An_override_folder_without_the_archive_is_a_download_failure()
    {
        using var temp = new TempDir();
        var (files, _) = Made(temp, HostOs.Linux);

        var error = await Assert.ThrowsAsync<MemoryException>(() =>
            new MemoryInstaller(files, temp.Combine("archives"), NullLogger.Instance)
                .EnsureAsync((_, _) => { }, CancellationToken.None));

        Assert.Equal(MemoryProblem.Download, error.Problem);
    }

    [Fact]
    public async Task An_archive_without_the_program_is_an_install_failure()
    {
        using var temp = new TempDir();
        var probe = MemoryRelease.For(HostOs.Linux, Architecture.X64)!;
        var bytes = TarGz("another-name");
        var files = new MemoryFiles(temp.Combine("memory"),
            probe with { Bytes = bytes.Length, Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)) });
        Directory.CreateDirectory(temp.Combine("archives"));
        await File.WriteAllBytesAsync(temp.Combine("archives", files.Archive.FileName), bytes);

        var error = await Assert.ThrowsAsync<MemoryException>(() =>
            new MemoryInstaller(files, temp.Combine("archives"), NullLogger.Instance)
                .EnsureAsync((_, _) => { }, CancellationToken.None));

        Assert.Equal(MemoryProblem.Install, error.Problem);
        Assert.False(files.IsInstalled());
    }
}
