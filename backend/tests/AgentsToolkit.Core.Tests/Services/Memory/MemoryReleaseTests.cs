using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Memory.Store;

namespace AgentsToolkit.Core.Tests.Services.Memory;

public sealed class MemoryReleaseTests
{
    [Theory]
    [InlineData(HostOs.Windows, Architecture.X64, "ai-memory-windows-x86_64.zip", "ai-memory.exe", true)]
    [InlineData(HostOs.Windows, Architecture.Arm64, "ai-memory-windows-x86_64.zip", "ai-memory.exe", true)]
    [InlineData(HostOs.MacOS, Architecture.X64, "ai-memory-macos-x86_64.tar.gz", "ai-memory", false)]
    [InlineData(HostOs.MacOS, Architecture.Arm64, "ai-memory-macos-aarch64.tar.gz", "ai-memory", false)]
    [InlineData(HostOs.Linux, Architecture.X64, "ai-memory-linux-x86_64.tar.gz", "ai-memory", false)]
    [InlineData(HostOs.Linux, Architecture.Arm64, "ai-memory-linux-aarch64.tar.gz", "ai-memory", false)]
    public void Each_system_has_its_one_pinned_archive(HostOs os, Architecture architecture, string file,
        string executable, bool zip)
    {
        var archive = MemoryRelease.For(os, architecture)!;

        Assert.Equal(file, archive.FileName);
        Assert.Equal(executable, archive.Executable);
        Assert.Equal(zip, archive.IsZip);
        Assert.Matches(@"\A[0-9a-f]{64}\z", archive.Sha256);
        Assert.InRange(archive.Bytes, 20_000_000, 35_000_000);
        Assert.Equal($"https://github.com/akitaonrails/ai-memory/releases/download/v{MemoryRelease.Version}/{file}",
            MemoryRelease.DownloadUri(archive).ToString());
    }

    [Fact]
    public void Another_architecture_has_none()
    {
        Assert.Null(MemoryRelease.For(HostOs.Linux, Architecture.Arm));
        Assert.Null(MemoryRelease.For(HostOs.Windows, Architecture.X86));
    }
}
