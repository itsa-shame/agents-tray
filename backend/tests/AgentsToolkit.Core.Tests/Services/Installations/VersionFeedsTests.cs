using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class VersionFeedsTests
{
    private const string Manifest = """
                                    {"version":"1.5.19","url":"https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.19-48/windows-x64/cli_windows_x64.exe","sha512":"aa"}
                                    """;

    private static readonly DateTimeOffset Start = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task A_fetched_list_is_kept_an_hour_then_fetched_again()
    {
        using var dir = new TempDir();
        var http = new FakeHttp
        {
            ["registry.npmjs.org"] = """{"dist-tags":{"latest":"2.1.332"},"versions":{"2.1.332":{},"2.1.330":{}}}"""
        };
        var now = Start;
        var feeds = Feeds(dir, http, HostOs.Windows, () => now);

        var first = await feeds.GetAsync(TestAgents.Find(AgentKind.Claude), false, CancellationToken.None);
        now = Start.AddMinutes(59);
        var cached = await feeds.GetAsync(TestAgents.Find(AgentKind.Claude), false, CancellationToken.None);
        now = Start.AddMinutes(61);
        await feeds.GetAsync(TestAgents.Find(AgentKind.Claude), false, CancellationToken.None);

        Assert.Equal(["2.1.332", "2.1.330"], first.List.Versions);
        Assert.Equal(first, cached);
        Assert.Equal(2, http.Asked.Count);
        Assert.Contains(("Accept", "application/vnd.npm.install-v1+json"), http.Headers[0]);
    }

    [Fact]
    public async Task Refresh_fetches_at_once_and_the_cache_survives_a_new_instance()
    {
        using var dir = new TempDir();
        var http = new FakeHttp
            { ["api.github.com"] = """[{"ref":"refs/tags/rust-v0.172.0"},{"ref":"refs/tags/rust-v0.171.0"}]""" };
        var feeds = Feeds(dir, http, HostOs.Linux, () => Start);

        await feeds.GetAsync(TestAgents.Find(AgentKind.Codex), false, CancellationToken.None);
        await feeds.GetAsync(TestAgents.Find(AgentKind.Codex), true, CancellationToken.None);
        var reopened = Feeds(dir, new FakeHttp(), HostOs.Linux, () => Start).Cached(AgentKind.Codex);

        Assert.Equal(2, http.Asked.Count);
        Assert.Equal(["0.172.0", "0.171.0"], reopened?.List.Versions);
        Assert.Equal("0.172.0", reopened?.List.Latest);
    }

    [Fact]
    public async Task Antigravity_on_windows_joins_winget_versions_and_the_manifest_and_remembers_the_build()
    {
        using var dir = new TempDir();
        var http = new FakeHttp
        {
            ["us-central1.run.app"] = Manifest,
            ["api.github.com"] = """[{"name":"1.5.17","type":"dir"},{"name":"1.5.18","type":"dir"}]"""
        };
        var feeds = Feeds(dir, http, HostOs.Windows, () => Start);

        var feed = await feeds.GetAsync(TestAgents.Find(AgentKind.Antigravity), false, CancellationToken.None);
        var latest = await feeds.AgyBuildAsync("1.5.19", CancellationToken.None);

        Assert.Equal(["1.5.19", "1.5.18", "1.5.17"], feed.List.Versions);
        Assert.Equal("1.5.19", feed.List.Latest);
        Assert.Contains("windows_amd64.json", http.Asked[0].AbsoluteUri);
        Assert.Equal(("1.5.19", HashKind.Sha512), (latest?.Version, latest?.HashKind));
        Assert.Equal(2, http.Asked.Count);
    }

    [Fact]
    public async Task An_older_antigravity_build_comes_from_its_winget_installer_manifest()
    {
        using var dir = new TempDir();
        var http = new FakeHttp
        {
            ["raw.githubusercontent.com"] = """
                                            Installers:
                                            - Architecture: x64
                                              InstallerUrl: https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.18-63/windows-x64/cli_windows_x64.exe
                                              InstallerSha256: A3C1
                                            """
        };
        var feeds = Feeds(dir, http, HostOs.Windows, () => Start);

        var build = await feeds.AgyBuildAsync("1.5.18", CancellationToken.None);
        var again = await feeds.AgyBuildAsync("1.5.18", CancellationToken.None);

        Assert.Equal(new AgyBuild("1.5.18",
            "https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.18-63/windows-x64/cli_windows_x64.exe",
            "a3c1", HashKind.Sha256), build);
        Assert.Equal(build, again);
        Assert.Single(http.Asked);
        Assert.EndsWith("/1.5.18/Google.AntigravityCLI.installer.yaml", http.Asked[0].AbsoluteUri);
    }

    [Fact]
    public async Task Antigravity_elsewhere_knows_only_builds_it_has_seen()
    {
        using var dir = new TempDir();
        var http = new FakeHttp
        {
            ["us-central1.run.app"] =
                Manifest.Replace("windows-x64/cli_windows_x64.exe", "darwin-arm64/cli_darwin_arm64.tar.gz")
        };
        var feeds = new VersionFeeds(http, dir.Combine("feeds.json"), HostOs.MacOS, Architecture.Arm64, false,
            () => Start);

        var feed = await feeds.GetAsync(TestAgents.Find(AgentKind.Antigravity), false, CancellationToken.None);

        Assert.Equal(["1.5.19"], feed.List.Versions);
        Assert.Null(await feeds.AgyBuildAsync("1.5.18", CancellationToken.None));
        Assert.Contains("darwin_arm64.json", Assert.Single(http.Asked).AbsoluteUri);
    }

    [Fact]
    public async Task A_network_error_reaches_the_caller_and_the_cache_stays()
    {
        using var dir = new TempDir();
        var feeds = Feeds(dir, new FakeHttp(), HostOs.Windows, () => Start);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            feeds.GetAsync(TestAgents.Find(AgentKind.Claude), true, CancellationToken.None));
        Assert.Null(feeds.Cached(AgentKind.Claude));
    }

    [Fact]
    public async Task Each_agent_is_listed_from_the_feed_it_names()
    {
        using var dir = new TempDir();
        var http = new FakeHttp
        {
            ["registry.npmjs.org"] = """{"dist-tags":{"latest":"2.1.332"},"versions":{"2.1.332":{}}}""",
            ["api.github.com"] = """[{"ref":"refs/tags/rust-v0.172.0"}]"""
        };
        var feeds = Feeds(dir, http, HostOs.Linux, () => Start);

        await feeds.GetAsync(TestAgents.Find(AgentKind.Claude), false, CancellationToken.None);
        await feeds.GetAsync(TestAgents.Find(AgentKind.Codex), false, CancellationToken.None);

        Assert.Equal(
        [
            "https://registry.npmjs.org/@anthropic-ai/claude-code",
            "https://api.github.com/repos/openai/codex/git/matching-refs/tags/rust-v"
        ], http.Asked.Select(uri => uri.AbsoluteUri));
    }

    private static VersionFeeds Feeds(TempDir dir, FakeHttp http, HostOs os, Func<DateTimeOffset> clock)
    {
        return new VersionFeeds(http, dir.Combine("feeds.json"), os, Architecture.X64, false, clock);
    }

    private sealed class FakeHttp : Dictionary<string, string>, IHttpText
    {
        public List<Uri> Asked { get; } = [];

        public List<IReadOnlyList<(string, string)>> Headers { get; } = [];

        public Task<string> GetAsync(Uri uri, IReadOnlyDictionary<string, string> headers, CancellationToken cancel)
        {
            Asked.Add(uri);
            Headers.Add(headers.Select(header => (header.Key, header.Value)).ToList());
            var answer = this.FirstOrDefault(entry => uri.Host.EndsWith(entry.Key, StringComparison.Ordinal)).Value;
            return answer is null ? throw new HttpRequestException("offline") : Task.FromResult(answer);
        }
    }
}