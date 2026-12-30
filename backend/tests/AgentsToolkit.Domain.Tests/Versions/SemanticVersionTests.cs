using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Domain.Tests.Versions;

public class SemanticVersionTests
{
    [Theory]
    [InlineData("2.1.332", 2, 1, 332, "")]
    [InlineData("v0.171.0", 0, 171, 0, "")]
    [InlineData("rust-v0.172.0", 0, 172, 0, "")]
    [InlineData("0.172.0-alpha.3", 0, 172, 0, "alpha.3")]
    [InlineData("1.5.18", 1, 5, 18, "")]
    public void Parses_release_and_prerelease_versions(string text, int major, int minor, int patch, string pre)
    {
        var version = SemanticVersion.Parse(text);

        Assert.NotNull(version);
        Assert.Equal((major, minor, patch, pre), (version.Major, version.Minor, version.Patch, version.Prerelease));
    }

    [Theory]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("2.1")]
    [InlineData("2.1.x")]
    [InlineData("0.171.0-win32-x64-")]
    public void Rejects_what_is_not_a_version(string text)
    {
        Assert.Null(SemanticVersion.Parse(text));
    }

    [Fact]
    public void Orders_by_numbers_and_puts_a_prerelease_before_its_release()
    {
        var sorted = new[] { "2.1.330", "2.1.4", "2.1.332-beta.1", "2.1.332", "10.0.0" }
            .Select(text => SemanticVersion.Parse(text)!)
            .Order()
            .Select(version => version.ToString())
            .ToList();

        Assert.Equal(["2.1.4", "2.1.330", "2.1.332-beta.1", "2.1.332", "10.0.0"], sorted);
    }

    [Theory]
    [InlineData("2.1.332 (Claude Code)", "2.1.332")]
    [InlineData("codex-cli 0.171.0", "0.171.0")]
    [InlineData("1.5.18\n", "1.5.18")]
    [InlineData("agy version 1.5.19-rc.1 (abc)", "1.5.19-rc.1")]
    [InlineData("2.1.332.0", "2.1.332")]
    public void Finds_the_version_in_a_tool_s_output(string output, string expected)
    {
        Assert.Equal(expected, SemanticVersion.Find(output)?.ToString());
    }

    [Fact]
    public void Nothing_in_the_output_is_null()
    {
        Assert.Null(SemanticVersion.Find("command not found"));
    }

    [Fact]
    public void A_release_has_no_prerelease_part()
    {
        Assert.True(SemanticVersion.Parse("0.171.0")!.IsRelease);
        Assert.False(SemanticVersion.Parse("0.171.0-alpha.1")!.IsRelease);
    }
}