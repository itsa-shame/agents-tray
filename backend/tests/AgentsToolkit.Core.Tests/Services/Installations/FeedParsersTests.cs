using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Installations.Models;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class FeedParsersTests
{
    [Fact]
    public void Npm_document_gives_the_releases_newest_first_and_its_channels()
    {
        const string json = """
                            {"name":"@anthropic-ai/claude-code","dist-tags":{"stable":"2.1.326","latest":"2.1.332","next":"2.1.333-dev.1"},
                             "versions":{"2.1.326":{},"2.1.332":{},"2.1.4":{},"2.1.333-dev.1":{},"0.171.0-win32-x64":{}}}
                            """;

        var feed = FeedParsers.Npm(json);

        Assert.Equal(["2.1.332", "2.1.326", "2.1.4"], feed.Versions);
        Assert.Equal(("2.1.332", "2.1.326"), (feed.Latest, feed.Stable));
    }

    [Fact]
    public void Npm_document_that_is_not_one_is_rejected()
    {
        Assert.Throws<FormatException>(() => FeedParsers.Npm("""{"error":"Not found"}"""));
    }

    [Fact]
    public void Github_tag_refs_give_the_releases_with_the_prefix_only()
    {
        const string json = """
                            [{"ref":"refs/tags/rust-v0.99.0"},{"ref":"refs/tags/rust-v0.172.0"},{"ref":"refs/tags/rust-v0.172.0-alpha.3"},
                             {"ref":"refs/tags/rust-vv0.81.0-alpha.11"},{"ref":"refs/tags/rust-vrust-v0.147.0"},{"ref":"refs/tags/rust-v0.171.0"}]
                            """;

        var feed = FeedParsers.GitHubTags(json, "rust-v");

        Assert.Equal(["0.172.0", "0.171.0", "0.99.0"], feed.Versions);
        Assert.Equal("0.172.0", feed.Latest);
        Assert.Null(feed.Stable);
    }

    [Fact]
    public void Agy_manifest_gives_its_version_url_and_hash()
    {
        const string json = """
                            {"version":"1.5.19","url":"https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.19-48/windows-x64/cli_windows_x64.exe",
                             "sha512":"122CE5"}
                            """;

        var build = FeedParsers.AgyManifest(json);

        Assert.Equal(new AgyBuild("1.5.19",
            "https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.19-48/windows-x64/cli_windows_x64.exe",
            "122ce5", HashKind.Sha512), build);
    }

    [Theory]
    [InlineData("""{"version":"1.5.19","url":"http://example.com/agy.exe","sha512":"ab"}""")]
    [InlineData("""{"version":"latest","url":"https://storage.googleapis.com/x","sha512":"ab"}""")]
    [InlineData("""{"version":"1.5.19","url":"https://storage.googleapis.com/x","sha512":"not hex"}""")]
    [InlineData("""{"version":"1.5.19","url":"https://evil.example/x","sha512":"ab"}""")]
    public void Agy_manifest_with_a_bad_field_or_an_unknown_host_is_rejected(string json)
    {
        Assert.Throws<FormatException>(() => FeedParsers.AgyManifest(json));
    }

    [Fact]
    public void Winget_listing_gives_the_version_folders()
    {
        const string json = """
                            [{"name":"1.5.9","type":"dir"},{"name":"1.5.19","type":"dir"},{"name":"1.0.0","type":"dir"},{"name":"README.md","type":"file"}]
                            """;

        Assert.Equal(["1.5.19", "1.5.9", "1.0.0"], FeedParsers.WinGetListing(json).Versions);
    }

    [Fact]
    public void Winget_installer_manifest_gives_the_build_of_the_architecture()
    {
        const string yaml = """
                            PackageIdentifier: Google.AntigravityCLI
                            PackageVersion: 1.5.18
                            InstallerType: portable
                            Installers:
                            - Architecture: x64
                              InstallerUrl: https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.18-63/windows-x64/cli_windows_x64.exe
                              InstallerSha256: A3C1DA45
                            - Architecture: arm64
                              InstallerUrl: https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.18-63/windows-arm/cli_windows_arm64.exe
                              InstallerSha256: 3700B2B1
                            ManifestType: installer
                            """;

        var arm = FeedParsers.WinGetInstaller(yaml, "1.5.18", "arm64");

        Assert.Equal(new AgyBuild("1.5.18",
            "https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.18-63/windows-arm/cli_windows_arm64.exe",
            "3700b2b1", HashKind.Sha256), arm);
        Assert.Null(FeedParsers.WinGetInstaller(yaml, "1.5.18", "x86"));
    }

    [Fact]
    public void Agy_platform_names_follow_the_install_script()
    {
        Assert.Equal("windows_amd64", FeedParsers.AgyPlatform(HostOs.Windows, Architecture.X64));
        Assert.Equal("darwin_arm64", FeedParsers.AgyPlatform(HostOs.MacOS, Architecture.Arm64));
        Assert.Equal("linux_amd64", FeedParsers.AgyPlatform(HostOs.Linux, Architecture.X64));
        Assert.Null(FeedParsers.AgyPlatform(HostOs.Linux, Architecture.X86));
    }
}