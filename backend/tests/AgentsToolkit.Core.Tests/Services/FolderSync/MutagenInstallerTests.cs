using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Core.Services.FolderSync.Mutagen;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

/// <summary>The first use's install from an archive (a made-up one whose hash the test pins) and the resumable download.</summary>
public sealed class MutagenInstallerTests
{
    /// <summary>A tar.gz like Mutagen's: the CLI, the agents' bundle, and what must not be taken.</summary>
    private static byte[] Archive(string executable)
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.Fastest, true))
        using (var tar = new TarWriter(gzip))
        {
            foreach (var (name, text) in new[]
                     {
                         (executable, "the cli"), ("./" + MutagenFiles.AgentBundleName, "the agents"),
                         ("../escape.txt", "outside"), ("README.md", "not wanted")
                     })
            {
                var entry = new PaxTarEntry(TarEntryType.RegularFile, name)
                    { DataStream = new MemoryStream(Encoding.UTF8.GetBytes(text)) };
                tar.WriteEntry(entry);
            }
        }

        return buffer.ToArray();
    }

    private static (MutagenFiles Files, byte[] Bytes) Made(TempDir temp, HostOs os = HostOs.Linux)
    {
        var probe = MutagenRelease.For(os, Architecture.X64)!;
        var bytes = Archive(probe.Executable);
        var archive = probe with { Bytes = bytes.Length, Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)) };
        return (new MutagenFiles(temp.Combine("mutagen"), archive), bytes);
    }

    [Fact]
    public async Task The_archive_from_the_override_folder_is_checked_and_only_its_two_files_are_unpacked()
    {
        using var temp = new TempDir();
        var (files, bytes) = Made(temp);
        Directory.CreateDirectory(temp.Combine("archives"));
        await File.WriteAllBytesAsync(temp.Combine("archives", files.Archive.FileName), bytes);

        await new MutagenInstaller(files, temp.Combine("archives"), NullLogger.Instance)
            .EnsureAsync((_, _) => { }, CancellationToken.None);

        Assert.True(files.IsInstalled());
        Assert.Equal("the cli", await File.ReadAllTextAsync(files.Executable));
        Assert.Equal(["installed", "mutagen", MutagenFiles.AgentBundleName],
            Directory.GetFiles(files.InstallDir).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.False(File.Exists(temp.Combine("escape.txt")));
        if (!OperatingSystem.IsWindows())
            Assert.True((File.GetUnixFileMode(files.Executable) & UnixFileMode.UserExecute) != 0);
    }

    [Fact]
    public async Task Another_archive_than_the_pinned_one_is_refused()
    {
        using var temp = new TempDir();
        var (files, bytes) = Made(temp);
        Directory.CreateDirectory(temp.Combine("archives"));
        bytes[^1] ^= 0xFF;
        await File.WriteAllBytesAsync(temp.Combine("archives", files.Archive.FileName), bytes);

        var error = await Assert.ThrowsAsync<MutagenException>(() =>
            new MutagenInstaller(files, temp.Combine("archives"), NullLogger.Instance)
                .EnsureAsync((_, _) => { }, CancellationToken.None));

        Assert.Equal(MutagenFailureKind.HashMismatch, error.Kind);
        Assert.False(files.IsInstalled());
    }

    [Fact]
    public async Task A_download_cut_short_goes_on_from_its_end_and_a_server_ignoring_the_range_sends_it_whole()
    {
        using var temp = new TempDir();
        var bytes = Enumerable.Range(0, 300_000).Select(i => (byte)(i * 7)).ToArray();
        var part = temp.Combine("staging", "archive.part");
        Directory.CreateDirectory(temp.Combine("staging"));
        await File.WriteAllBytesAsync(part, bytes[..100_000]);
        using var server = new RangeServer(bytes, true);

        await MutagenDownload.DownloadAsync(server.Uri, part, bytes.Length, (_, _) => { }, CancellationToken.None);

        Assert.Equal(bytes, await File.ReadAllBytesAsync(part));
        Assert.Equal("bytes=100000-", server.Ranges.Single());

        await File.WriteAllBytesAsync(part, bytes[..50_000]);
        using var whole = new RangeServer(bytes, false);
        await MutagenDownload.DownloadAsync(whole.Uri, part, bytes.Length, (_, _) => { }, CancellationToken.None);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(part));
    }

    [Fact]
    public async Task A_refused_download_is_a_download_failure()
    {
        using var temp = new TempDir();
        using var server = new RangeServer(null, false);

        var error = await Assert.ThrowsAsync<MutagenException>(() => MutagenDownload.DownloadAsync(server.Uri,
            temp.Combine("x.part"), 10, (_, _) => { }, CancellationToken.None));

        Assert.Equal(MutagenFailureKind.Download, error.Kind);
    }

    /// <summary>A one-request-at-a-time HTTP server on a loopback port: the bytes, from a range when it honours them; 404 without bytes.</summary>
    private sealed class RangeServer : IDisposable
    {
        public Uri Uri { get; }

        public List<string> Ranges { get; } = [];

        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly Task _serving;

        public RangeServer(byte[]? bytes, bool honourRanges)
        {
            _listener.Start();
            Uri = new Uri($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/archive.tar.gz");
            _serving = Task.Run(() => ServeAsync(bytes, honourRanges));
        }

        public void Dispose()
        {
            _listener.Stop();
            try
            {
                _serving.Wait(TimeSpan.FromSeconds(5));
            }
            catch (AggregateException)
            {
                // The listener stopped under an accept: the server is done.
            }
        }

        private async Task ServeAsync(byte[]? bytes, bool honourRanges)
        {
            using var client = await _listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
            var from = 0;
            while (await reader.ReadLineAsync() is { Length: > 0 } line)
            {
                if (!line.StartsWith("Range:", StringComparison.OrdinalIgnoreCase)) continue;

                var value = line["Range:".Length..].Trim();
                Ranges.Add(value);
                if (honourRanges) from = int.Parse(value["bytes=".Length..].TrimEnd('-'), System.Globalization.CultureInfo.InvariantCulture);
            }

            var head = bytes is null
                ? "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"
                : from > 0
                    ? $"HTTP/1.1 206 Partial Content\r\nContent-Length: {bytes.Length - from}\r\nContent-Range: bytes {from}-{bytes.Length - 1}/{bytes.Length}\r\nConnection: close\r\n\r\n"
                    : $"HTTP/1.1 200 OK\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(head));
            if (bytes is not null) await stream.WriteAsync(bytes.AsMemory(from));
        }
    }
}
