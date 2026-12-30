using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>
///     The one build of the shared memory's store the tray uses (ai-memory; docs/shared-memory/PLAN.md, decisions 2 and
///     12): its version and, per system, the release archive's name, size and SHA-256 (the digests of the release's
///     assets). No other build is accepted: a download whose hash differs is thrown away. Windows on Arm takes the x64
///     build, as the store's own installer does.
/// </summary>
public static class MemoryRelease
{
    public const string Version = "3.7.5";

    /// <summary>Where the archives are downloaded from (a test sandbox rewrites the address: <see cref="Machine.Url(Uri)" />).</summary>
    public const string DownloadBase = "https://github.com/akitaonrails/ai-memory/releases/download/v" + Version + "/";

    private const string WindowsArchive = "ai-memory-windows-x86_64.zip";
    private const long WindowsBytes = 30_041_099;
    private const string WindowsSha256 = "993a35603df975c4e7bcde4d197a2ebff5b2acf598227c258b81f523e2b66b74";

    private static readonly IReadOnlyList<MemoryArchive> Archives =
    [
        new(HostOs.Windows, Architecture.X64, WindowsArchive, WindowsBytes, WindowsSha256),
        new(HostOs.Windows, Architecture.Arm64, WindowsArchive, WindowsBytes, WindowsSha256),
        new(HostOs.MacOS, Architecture.X64, "ai-memory-macos-x86_64.tar.gz", 26_216_786,
            "5d18d51222fbd286e8fba189c3e9c6900632351059c9fa5ec9cf988f5774ffc2"),
        new(HostOs.MacOS, Architecture.Arm64, "ai-memory-macos-aarch64.tar.gz", 24_328_681,
            "0778983ea1e072d7d0e8deced591827d0287658009250713e1da8f756122d5d0"),
        new(HostOs.Linux, Architecture.X64, "ai-memory-linux-x86_64.tar.gz", 26_851_781,
            "e9579b045c90376efa853b06ee4619894d428e2bde7f09e83af898651356d77a"),
        new(HostOs.Linux, Architecture.Arm64, "ai-memory-linux-aarch64.tar.gz", 25_107_230,
            "5e934d18dcabdb996cca7b9f98315fff97656522d7ee297b00af0a0287294b97")
    ];

    /// <summary>The archive for a system; null where the store publishes none the tray accepts.</summary>
    public static MemoryArchive? For(HostOs os, Architecture architecture)
    {
        return Archives.FirstOrDefault(archive => archive.Os == os && archive.Architecture == architecture);
    }

    /// <summary>The archive of that file name (a server names the one of its own system); null for any other name.</summary>
    public static MemoryArchive? Named(string? fileName)
    {
        return Archives.FirstOrDefault(archive => archive.FileName == fileName);
    }

    /// <summary>The archive for this computer; null on another architecture than x64 and arm64.</summary>
    public static MemoryArchive? ForThisComputer()
    {
        return For(Host.Current, RuntimeInformation.OSArchitecture);
    }

    public static Uri DownloadUri(MemoryArchive archive)
    {
        return new Uri(DownloadBase + archive.FileName);
    }
}
