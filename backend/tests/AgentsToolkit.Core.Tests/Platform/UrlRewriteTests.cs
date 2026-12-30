using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Tests.Platform;

public class UrlRewriteTests
{
    private static readonly UrlRewrite Hub = new([
        new UrlPrefix("https://api.github.com/", "http://127.0.0.1:5000/github/"),
        new UrlPrefix("https://api.github.com/repos/microsoft/winget-pkgs/", "http://127.0.0.1:5000/winget/")
    ], true);

    [Fact]
    public void The_longest_matching_prefix_wins_and_the_rest_of_the_url_stays()
    {
        Assert.Equal("http://127.0.0.1:5000/winget/contents/manifests?ref=master",
            Hub.Rewrite(new Uri("https://api.github.com/repos/microsoft/winget-pkgs/contents/manifests?ref=master"))!
                .OriginalString);
        Assert.Equal("http://127.0.0.1:5000/github/repos/openai/codex/git/matching-refs/tags/rust-v",
            Hub.Rewrite(new Uri("https://api.github.com/repos/openai/codex/git/matching-refs/tags/rust-v"))!
                .OriginalString);
    }

    [Fact]
    public void Prefixes_match_whatever_the_case_of_scheme_and_host()
    {
        Assert.Equal("http://127.0.0.1:5000/github/x", Hub.Rewrite(new Uri("HTTPS://API.GITHUB.COM/x"))!.OriginalString);
    }

    [Fact]
    public void An_unmatched_url_is_blocked_or_left_alone()
    {
        var blocked = Hub.Rewrite(new Uri("https://storage.googleapis.com/build.tar.gz"))!;
        var open = (Hub with { BlockOthers = false }).Rewrite(new Uri("https://storage.googleapis.com/build.tar.gz"));

        Assert.StartsWith(UrlRewrite.Blocked, blocked.OriginalString);
        Assert.Contains(Uri.EscapeDataString("https://storage.googleapis.com/build.tar.gz"), blocked.OriginalString);
        Assert.Null(open);
    }
}
