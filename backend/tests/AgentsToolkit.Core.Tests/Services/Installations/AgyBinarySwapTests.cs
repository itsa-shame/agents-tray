using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class AgyBinarySwapTests
{
    [Fact]
    public void Swapping_keeps_the_old_binary_as_a_backup_of_its_version()
    {
        using var dir = new TempDir();
        var exe = dir.Write(Path.Combine("bin", "agy.exe"), "old build");
        var staged = dir.Write("staged.exe", "new build");
        var swap = new AgyBinarySwap(dir.Combine("backups"), HostOs.Windows);

        swap.Install(exe, "1.5.19", staged);

        Assert.Equal("new build", File.ReadAllText(exe));
        Assert.Equal("old build", File.ReadAllText(dir.Combine("backups", "1.5.19", "agy.exe")));
        Assert.Equal(dir.Combine("backups", "1.5.19", "agy.exe"), swap.Backup("1.5.19"));
        Assert.Null(swap.Backup("1.5.18"));
    }

    [Fact]
    public void On_windows_the_running_binary_is_moved_aside_and_cleared_next_time()
    {
        using var dir = new TempDir();
        var exe = dir.Write(Path.Combine("bin", "agy.exe"), "v1");
        var swap = new AgyBinarySwap(dir.Combine("backups"), HostOs.Windows);

        swap.Install(exe, "1.5.17", dir.Write("a.exe", "v2"));
        swap.Install(exe, "1.5.18", dir.Write("b.exe", "v3"));

        Assert.Equal("v3", File.ReadAllText(exe));
        Assert.Equal(["agy.exe"], Directory.GetFiles(dir.Combine("bin")).Select(Path.GetFileName));
    }

    [Fact]
    public void An_unknown_current_version_is_not_backed_up_and_backups_beyond_five_are_dropped_oldest_first()
    {
        using var dir = new TempDir();
        var exe = dir.Write(Path.Combine("bin", "agy"), "current");
        foreach (var version in new[] { "1.5.10", "1.5.11", "1.5.12", "1.5.13", "1.5.14" })
            dir.Write(Path.Combine("backups", version, "agy"), version);

        var swap = new AgyBinarySwap(dir.Combine("backups"), HostOs.Linux);
        swap.Install(exe, null, dir.Write("staged", "next"));
        swap.Install(exe, "1.5.20", dir.Write("staged2", "after"));

        Assert.Equal(["1.5.11", "1.5.12", "1.5.13", "1.5.14", "1.5.20"],
            Directory.GetDirectories(dir.Combine("backups")).Select(Path.GetFileName).Order());
    }

    [Theory]
    [InlineData(HashKind.Sha256)]
    [InlineData(HashKind.Sha512)]
    public void The_hash_must_match_the_build(HashKind kind)
    {
        using var dir = new TempDir();
        var file = dir.Write("download", "payload");
        var bytes = Encoding.UTF8.GetBytes("payload");
        var hash = Convert.ToHexStringLower(kind == HashKind.Sha256 ? SHA256.HashData(bytes) : SHA512.HashData(bytes));

        Assert.True(AgyBinarySwap.HashMatches(file,
            new AgyBuild("1.5.18", "https://storage.googleapis.com/x", hash, kind)));
        Assert.False(AgyBinarySwap.HashMatches(file,
            new AgyBuild("1.5.18", "https://storage.googleapis.com/x", "00" + hash[2..], kind)));
    }

    [Fact]
    public void The_binary_comes_out_of_a_tar_gz_archive_by_name()
    {
        using var dir = new TempDir();
        var archive = dir.Combine("cli.tar.gz");
        using (var output = File.Create(archive))
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest))
        using (var tar = new TarWriter(gzip))
        {
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "README")
                { DataStream = new MemoryStream("readme"u8.ToArray()) });
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "antigravity")
                { DataStream = new MemoryStream("binary"u8.ToArray()) });
        }

        var extracted = AgyBinarySwap.Extract(archive, "antigravity", dir.Combine("out"));

        Assert.Equal("binary", File.ReadAllText(extracted));
        Assert.Throws<InvalidDataException>(() => AgyBinarySwap.Extract(archive, "agy", dir.Combine("out2")));
    }
}