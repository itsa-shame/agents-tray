using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.FolderSync.Mutagen;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public sealed class MutagenReleaseTests
{
    [Theory]
    [InlineData(HostOs.Windows, Architecture.X64, "mutagen_windows_amd64_v0.18.1.tar.gz", "mutagen.exe")]
    [InlineData(HostOs.Windows, Architecture.Arm64, "mutagen_windows_arm64_v0.18.1.tar.gz", "mutagen.exe")]
    [InlineData(HostOs.MacOS, Architecture.X64, "mutagen_darwin_amd64_v0.18.1.tar.gz", "mutagen")]
    [InlineData(HostOs.MacOS, Architecture.Arm64, "mutagen_darwin_arm64_v0.18.1.tar.gz", "mutagen")]
    [InlineData(HostOs.Linux, Architecture.X64, "mutagen_linux_amd64_v0.18.1.tar.gz", "mutagen")]
    [InlineData(HostOs.Linux, Architecture.Arm64, "mutagen_linux_arm64_v0.18.1.tar.gz", "mutagen")]
    public void Each_system_has_its_one_pinned_archive(HostOs os, Architecture architecture, string file, string executable)
    {
        var archive = MutagenRelease.For(os, architecture)!;

        Assert.Equal(file, archive.FileName);
        Assert.Equal(executable, archive.Executable);
        Assert.Matches(@"\A[0-9a-f]{64}\z", archive.Sha256);
        Assert.InRange(archive.Bytes, 100_000_000, 110_000_000);
        Assert.Equal("https://github.com/mutagen-io/mutagen/releases/download/v0.18.1/" + file,
            MutagenRelease.DownloadUri(archive).ToString());
    }

    [Fact]
    public void Another_architecture_has_none()
    {
        Assert.Null(MutagenRelease.For(HostOs.Linux, Architecture.Arm));
        Assert.Null(MutagenRelease.For(HostOs.Windows, Architecture.X86));
    }
}
