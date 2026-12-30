using AgentsToolkit.Sandbox.Services.WinGet;
using AgentsToolkit.Sandbox.Services.WinGet.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.WinGet;

public class WinGetSourceTests
{
    private const string VersionData = """
                                       sV: 1.0
                                       vD:
                                       - v: 2.0.8
                                         rP: manifests/a/Anthropic/ClaudeCode/2.0.8/Anthropic.ClaudeCode.merged.yaml
                                         s256H: 11
                                       - v: 2.1.0
                                         rP: manifests/a/Anthropic/ClaudeCode/2.1.0/Anthropic.ClaudeCode.merged.yaml
                                         s256H: 22
                                       """;

    [Fact]
    public void The_version_list_gives_each_version_and_its_manifest()
    {
        Assert.Equal(
        [
            ("2.0.8", "manifests/a/Anthropic/ClaudeCode/2.0.8/Anthropic.ClaudeCode.merged.yaml"),
            ("2.1.0", "manifests/a/Anthropic/ClaudeCode/2.1.0/Anthropic.ClaudeCode.merged.yaml")
        ], WinGetSource.Versions(VersionData));
    }

    [Fact]
    public void Without_a_version_the_newest_is_picked()
    {
        var versions = WinGetSource.Versions(VersionData);

        Assert.EndsWith("/2.1.0/Anthropic.ClaudeCode.merged.yaml", WinGetSource.Pick(versions, null));
        Assert.EndsWith("/2.0.8/Anthropic.ClaudeCode.merged.yaml", WinGetSource.Pick(versions, "2.0.8"));
        Assert.Null(WinGetSource.Pick(versions, "1.0.0"));
    }
}
