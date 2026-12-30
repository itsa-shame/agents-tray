using AgentsToolkit.Sandbox.Services.WinGet;
using AgentsToolkit.Sandbox.Services.WinGet.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.WinGet;

public class WinGetManifestTests
{
    [Fact]
    public void A_portable_installer_gives_its_url_hash_and_command()
    {
        var manifest = WinGetManifest.Parse("""
                                            PackageIdentifier: Anthropic.ClaudeCode
                                            PackageVersion: 2.1.0
                                            PackageName: Claude Code
                                            Installers:
                                            - Architecture: x64
                                              InstallerType: portable
                                              Commands:
                                              - claude
                                              InstallerUrl: https://downloads.claude.ai/claude-code-releases/2.1.0/win32-x64/claude.exe
                                              InstallerSha256: AB12
                                            - Architecture: arm64
                                              InstallerType: portable
                                              Commands:
                                              - claude
                                              InstallerUrl: https://downloads.claude.ai/claude-code-releases/2.1.0/win32-arm64/claude.exe
                                              InstallerSha256: CD34
                                            ManifestType: merged
                                            """);

        Assert.Equal(("Anthropic.ClaudeCode", "2.1.0", "Claude Code"), (manifest.Id, manifest.Version, manifest.Name));
        Assert.Equal(new WinGetInstaller("arm64", "portable",
            "https://downloads.claude.ai/claude-code-releases/2.1.0/win32-arm64/claude.exe", "CD34", null, null, "claude"),
            manifest.For("arm64"));
        Assert.Equal("AB12", manifest.For("x64")?.Sha256);
    }

    [Fact]
    public void A_zip_installer_gives_the_portable_file_inside_and_its_alias()
    {
        var manifest = WinGetManifest.Parse("""
                                            PackageIdentifier: OpenAI.Codex
                                            PackageVersion: 0.172.0
                                            Installers:
                                            - Architecture: x64
                                              InstallerType: zip
                                              NestedInstallerType: portable
                                              NestedInstallerFiles:
                                              - RelativeFilePath: codex-x86_64-pc-windows-msvc.exe
                                                PortableCommandAlias: codex
                                              InstallerUrl: https://github.com/openai/codex/releases/download/rust-v0.172.0/codex-x86_64-pc-windows-msvc.exe.zip
                                              InstallerSha256: EF56
                                            """);

        var installer = manifest.For("x64");

        Assert.Equal(("zip", "portable", "codex-x86_64-pc-windows-msvc.exe", "codex"),
            (installer?.Type, installer?.NestedType, installer?.NestedFile, installer?.Command));
        Assert.Equal("OpenAI.Codex", manifest.Name);
        // A machine whose architecture the package lacks gets the x64 build, as WinGet falls back on arm64.
        Assert.Same(installer, manifest.For("arm64"));
    }
}
