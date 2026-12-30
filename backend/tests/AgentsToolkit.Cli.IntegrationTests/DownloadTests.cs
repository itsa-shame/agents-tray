using System.Security.Cryptography;
using AgentsToolkit.Cli.Commands;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Core.Services.Installations.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.IntegrationTests;

/// <summary>
///     switch's download of an Antigravity CLI build from a real HTTP server: the published hash decides whether the
///     file is kept, and an archive is unpacked to the binary inside.
/// </summary>
public sealed class DownloadTests(BuildServer server) : IClassFixture<BuildServer>, IDisposable
{
    private string Staging => _dir.Combine("staging");

    private readonly TempDir _dir = new();
    private readonly ListLogger _logger = new();

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public async Task A_build_whose_sha512_matches_is_staged()
    {
        var url = server.Url("agy");

        var staged = await SwitchCommand.DownloadAsync(Staging, Build(url, server.Binary, HashKind.Sha512), _logger);

        Assert.Equal(server.Binary, await File.ReadAllBytesAsync(staged));
        var lines = _logger.At(LogLevel.Information);
        Assert.Equal($"> download {url}", lines[0]);
        Assert.Contains("  3 / 3 MB", lines);
        Assert.Equal("  Sha512 checked.", lines[^1]);
    }

    [Fact]
    public async Task A_build_whose_sha256_matches_is_staged()
    {
        var staged = await SwitchCommand.DownloadAsync(Staging,
            Build(server.Url("agy"), server.Binary, HashKind.Sha256), _logger);

        Assert.Equal(server.Binary, await File.ReadAllBytesAsync(staged));
        Assert.Equal("  Sha256 checked.", _logger.At(LogLevel.Information)[^1]);
    }

    [Fact]
    public async Task A_build_whose_hash_differs_is_deleted()
    {
        var build = Build(server.Url("agy"), [1, 2, 3], HashKind.Sha512);

        var failure = await Assert.ThrowsAsync<InvalidDataException>(() =>
            SwitchCommand.DownloadAsync(Staging, build, _logger));

        Assert.Contains("does not match its published hash", failure.Message);
        Assert.Empty(Directory.GetFiles(Staging, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task An_archive_is_unpacked_to_its_binary_and_removed()
    {
        var staged = await SwitchCommand.DownloadAsync(Staging,
            Build(server.Url("agy.tar.gz"), server.Archive, HashKind.Sha512), _logger);

        Assert.Equal("antigravity", Path.GetFileName(staged));
        Assert.Equal(server.Binary, await File.ReadAllBytesAsync(staged));
        Assert.False(File.Exists(Path.Combine(Staging, "agy.tar.gz")));
    }

    [Fact]
    public async Task A_missing_build_fails_and_leaves_no_file()
    {
        var build = Build(server.Url("nosuch"), server.Binary, HashKind.Sha512);

        await Assert.ThrowsAsync<HttpRequestException>(() => SwitchCommand.DownloadAsync(Staging, build, _logger));

        Assert.Empty(Directory.GetFiles(Staging, "*", SearchOption.AllDirectories));
    }

    /// <summary>A build of <paramref name="url" /> published with the hash of <paramref name="content" />.</summary>
    private static AgyBuild Build(string url, byte[] content, HashKind kind)
    {
        var hash = kind == HashKind.Sha256 ? SHA256.HashData(content) : SHA512.HashData(content);
        return new AgyBuild("9.9.9", url, Convert.ToHexStringLower(hash), kind);
    }
}
