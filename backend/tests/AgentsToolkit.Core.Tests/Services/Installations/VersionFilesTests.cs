using AgentsToolkit.Core.Services.Installations.Scan;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class VersionFilesTests
{
    [Fact]
    public void Reads_the_version_of_an_npm_package()
    {
        using var dir = new TempDir();
        var file = dir.Write("package.json",
            """{"name":"@openai/codex","version":"0.171.0","bin":{"codex":"bin/codex.js"}}""");

        Assert.Equal("0.171.0", VersionFiles.PackageJsonVersion(file));
    }

    [Fact]
    public void A_missing_or_broken_package_file_has_no_version()
    {
        using var dir = new TempDir();
        var broken = dir.Write("package.json", "{ not json");

        Assert.Null(VersionFiles.PackageJsonVersion(broken));
        Assert.Null(VersionFiles.PackageJsonVersion(dir.Combine("missing.json")));
        Assert.Null(VersionFiles.PackageJsonVersion(dir.Write("other.json", """{"version":"latest"}""")));
    }

    [Theory]
    [InlineData("2.1.332", "2.1.332")]
    [InlineData("1.5.18,6386224290725888", "1.5.18")]
    [InlineData("0.172.0-x86_64-pc-windows-msvc", "0.172.0")]
    [InlineData("latest", null)]
    public void Reads_a_version_from_a_folder_name(string name, string? expected)
    {
        Assert.Equal(expected, VersionFiles.FolderVersion(name)?.ToString());
    }

    [Fact]
    public void Reads_the_package_version_from_dpkg_status()
    {
        const string status = """
                              Package: curl
                              Status: install ok installed
                              Version: 8.5.0-2

                              Package: claude-code
                              Status: install ok installed
                              Version: 2.1.330-1

                              """;

        Assert.Equal("2.1.330", VersionFiles.DpkgVersion(status, "claude-code"));
        Assert.Null(VersionFiles.DpkgVersion(status, "codex"));
    }

    [Fact]
    public void A_removed_dpkg_package_does_not_count()
    {
        const string status = """
                              Package: claude-code
                              Status: deinstall ok config-files
                              Version: 2.1.330-1
                              """;

        Assert.Null(VersionFiles.DpkgVersion(status, "claude-code"));
    }

    [Fact]
    public void Reads_the_package_version_from_the_apk_database()
    {
        const string installed = """
                                 P:musl
                                 V:1.2.5-r0

                                 P:claude-code
                                 V:2.1.331-r0
                                 """;

        Assert.Equal("2.1.331", VersionFiles.ApkVersion(installed, "claude-code"));
        Assert.Null(VersionFiles.ApkVersion(installed, "codex"));
    }
}