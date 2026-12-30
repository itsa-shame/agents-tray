using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     The one Mutagen build the tray uses (docs/remote-agents/PLAN.md, decision 16): its version and, per system, the
///     official archive's name, size and SHA-256 (checked against the release's <c>SHA256SUMS</c>,
///     docs/remote-agents/measurements/s4-s5-folders.md). No other build is accepted: a download whose hash differs is
///     thrown away. Each archive holds the CLI and <c>mutagen-agents.tar.gz</c> (the agent of every platform, from which
///     the CLI takes the server's when it installs it there).
/// </summary>
public static class MutagenRelease
{
    public const string Version = "0.18.1";

    /// <summary>Where the archives are downloaded from (a test sandbox rewrites the address: <see cref="Machine.Url(Uri)" />).</summary>
    public const string DownloadBase = "https://github.com/mutagen-io/mutagen/releases/download/v" + Version + "/";

    private static readonly IReadOnlyList<MutagenArchive> Archives =
    [
        new(HostOs.Windows, Architecture.X64, "mutagen_windows_amd64_v0.18.1.tar.gz", 102_386_176,
            "3e237e77f69959ed520a0f877330a431507bb0a85d9da7919764ba0c87b702c7"),
        new(HostOs.Windows, Architecture.Arm64, "mutagen_windows_arm64_v0.18.1.tar.gz", 101_881_128,
            "9ac53447e46f019be9d37f49c00eeed8635966b885ed29ef06b3ff19afdee532"),
        new(HostOs.MacOS, Architecture.X64, "mutagen_darwin_amd64_v0.18.1.tar.gz", 102_340_208,
            "7d06f7d8fcfe90bc7e55cc834a2f2f20c2e0af9ea9bc35911fc4341ad56a9bbf"),
        new(HostOs.MacOS, Architecture.Arm64, "mutagen_darwin_arm64_v0.18.1.tar.gz", 101_929_802,
            "6f810416d9e5fc4fd5e18431146f8b3c5a2056ba5a24f76c1e66da86eb3257e2"),
        new(HostOs.Linux, Architecture.X64, "mutagen_linux_amd64_v0.18.1.tar.gz", 102_172_827,
            "7735286c778cc438418209f24d03a64f3a0151c8065ef0fe079cfaf093af6f8f"),
        new(HostOs.Linux, Architecture.Arm64, "mutagen_linux_arm64_v0.18.1.tar.gz", 101_769_445,
            "bcba735aebf8cbc11da9b3742118a665599ac697fa06bc5751cac8dcd540db8a")
    ];

    /// <summary>The archive for a system; null where Mutagen publishes none the tray accepts.</summary>
    public static MutagenArchive? For(HostOs os, Architecture architecture)
    {
        return Archives.FirstOrDefault(archive => archive.Os == os && archive.Architecture == architecture);
    }

    /// <summary>The archive for this computer; null on another architecture than x64 and arm64.</summary>
    public static MutagenArchive? ForThisComputer()
    {
        return For(Host.Current, RuntimeInformation.OSArchitecture);
    }

    public static Uri DownloadUri(MutagenArchive archive)
    {
        return new Uri(DownloadBase + archive.FileName);
    }
}
