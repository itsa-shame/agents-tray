using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using AgentsTray.Core.IO;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Versions;

/// <summary>Fetches a public URL as text; throws on a network error or an unsuccessful status.</summary>
public interface IHttpText
{
    Task<string> GetAsync(Uri uri, IReadOnlyDictionary<string, string> headers, CancellationToken cancel);
}

/// <summary>One agent's version list and when it was fetched.</summary>
public sealed record AgentFeed(AgentKind Agent, VersionList List, DateTimeOffset FetchedAt);

/// <summary>
///     The versions each agent can be switched to, from the public feeds, kept an hour in
///     <c>&lt;data&gt;/versions/feeds.json</c>:
///     Claude Code from the npm registry (with its <c>latest</c> and <c>stable</c> channels), Codex from its GitHub
///     release
///     tags, the Antigravity CLI from its update manifest (the latest build) and, on Windows, winget-pkgs (every build
///     since 1.0.0). Every Antigravity build seen (version, URL, hash) is remembered per platform, so a version once
///     offered can be installed again later even where winget-pkgs does not reach (macOS, Linux).
/// </summary>
public sealed class VersionFeeds(
    IHttpText http,
    string cacheFile,
    HostOs os,
    Architecture architecture,
    bool musl,
    Func<DateTimeOffset> clock)
{
    public const int MaxVersions = 60;

    private const string AgyManifestBase =
        "https://antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/";

    private const string WinGetFolder = "manifests/g/Google/AntigravityCLI";
    public static readonly TimeSpan Fresh = TimeSpan.FromHours(1);

    private static readonly IReadOnlyDictionary<string, string> NpmHeaders =
        new Dictionary<string, string> { ["Accept"] = "application/vnd.npm.install-v1+json" };

    private static readonly IReadOnlyDictionary<string, string> GitHubHeaders =
        new Dictionary<string, string> { ["Accept"] = "application/vnd.github+json" };

    private static readonly IReadOnlyDictionary<string, string> NoHeaders = new Dictionary<string, string>();

    private readonly object _lock = new();

    /// <summary>The manifest's platform name here; null where the Antigravity CLI has no build.</summary>
    public string? AgyPlatform => FeedParsers.AgyPlatform(os, architecture, musl);

    /// <summary>What the cache holds for the agent, however old; null when nothing was fetched yet.</summary>
    public AgentFeed? Cached(AgentKind agent)
    {
        lock (_lock)
        {
            return Load().Feeds.GetValueOrDefault(agent);
        }
    }

    /// <summary>
    ///     The cached list while it is fresh (unless <paramref name="refresh" />), else fetched; throws on network or
    ///     format errors.
    /// </summary>
    public async Task<AgentFeed> GetAsync(AgentKind agent, bool refresh, CancellationToken cancel)
    {
        if (!refresh && Cached(agent) is { } cached && clock() - cached.FetchedAt < Fresh) return cached;

        var list = agent switch
        {
            AgentKind.Claude => FeedParsers.Npm(
                await http.GetAsync(new Uri("https://registry.npmjs.org/@anthropic-ai/claude-code"), NpmHeaders,
                    cancel)),
            AgentKind.Codex => FeedParsers.GitHubTags(
                await http.GetAsync(new Uri("https://api.github.com/repos/openai/codex/git/matching-refs/tags/rust-v"),
                    GitHubHeaders, cancel), "rust-v"),
            _ => await AgyListAsync(cancel)
        };
        var feed = new AgentFeed(agent, list with { Versions = list.Versions.Take(MaxVersions).ToList() }, clock());
        lock (_lock)
        {
            var cache = Load();
            Save(cache with { Feeds = new Dictionary<AgentKind, AgentFeed>(cache.Feeds) { [agent] = feed } });
        }

        return feed;
    }

    /// <summary>
    ///     Where to download an Antigravity CLI version for this platform: a build seen before, else (Windows) its winget-pkgs
    ///     installer manifest; null when no source has it.
    /// </summary>
    public async Task<AgyBuild?> AgyBuildAsync(string version, CancellationToken cancel)
    {
        if (AgyPlatform is not { } platform) return null;

        lock (_lock)
        {
            if (Load().AgyBuilds.GetValueOrDefault(platform)?.FirstOrDefault(build => build.Version == version) is
                { } known) return known;
        }

        if (os != HostOs.Windows || FeedParsers.WinGetArchitecture(architecture) is not { } arch ||
            SemanticVersion.Parse(version) is null) return null;

        var yaml = await http.GetAsync(
            new Uri(
                $"https://raw.githubusercontent.com/microsoft/winget-pkgs/master/{WinGetFolder}/{version}/Google.AntigravityCLI.installer.yaml"),
            NoHeaders, cancel);
        var build = FeedParsers.WinGetInstaller(yaml, version, arch);
        if (build is not null) Remember(platform, build);

        return build;
    }

    private async Task<VersionList> AgyListAsync(CancellationToken cancel)
    {
        if (AgyPlatform is not { } platform) return VersionList.Empty;

        var latest =
            FeedParsers.AgyManifest(await http.GetAsync(new Uri(AgyManifestBase + platform + ".json"), NoHeaders,
                cancel));
        Remember(platform, latest);
        var listed = os == HostOs.Windows
            ? FeedParsers.WinGetListing(await http.GetAsync(
                new Uri($"https://api.github.com/repos/microsoft/winget-pkgs/contents/{WinGetFolder}"), GitHubHeaders,
                cancel)).Versions
            : [];
        IReadOnlyList<string> known;
        lock (_lock)
        {
            known = Load().AgyBuilds.GetValueOrDefault(platform)?.Select(build => build.Version).ToList() ?? [];
        }

        var versions = listed.Concat(known).Append(latest.Version)
            .Select(SemanticVersion.Parse).OfType<SemanticVersion>().Distinct().OrderDescending()
            .Select(version => version.ToString()).ToList();
        return new VersionList(versions, latest.Version, null);
    }

    private void Remember(string platform, AgyBuild build)
    {
        lock (_lock)
        {
            var cache = Load();
            var builds = cache.AgyBuilds.GetValueOrDefault(platform) ?? [];
            if (builds.Contains(build)) return;

            var updated = builds.Where(known => known.Version != build.Version).Prepend(build).Take(MaxVersions)
                .ToList();
            Save(cache with
            {
                AgyBuilds = new Dictionary<string, IReadOnlyList<AgyBuild>>(cache.AgyBuilds)
                    { [platform] = updated }
            });
        }
    }

    private Cache Load()
    {
        var feeds = new Dictionary<AgentKind, AgentFeed>();
        var builds = new Dictionary<string, IReadOnlyList<AgyBuild>>(StringComparer.Ordinal);
        using var document = JsonRead.TryParse(VersionFiles.TryRead(cacheFile));
        if (document is null || !document.RootElement.IsObject()) return new Cache(feeds, builds);

        if (document.RootElement.Obj("feeds") is { } feedsElement && feedsElement.IsObject())
            foreach (var item in feedsElement.EnumerateObject())
                if (AgentKinds.Parse(item.Name) is { } agent && ReadFeed(agent, item.Value) is { } feed)
                    feeds[agent] = feed;

        if (document.RootElement.Obj("agyBuilds") is { } buildsElement && buildsElement.IsObject())
            foreach (var item in buildsElement.EnumerateObject()
                         .Where(item => item.Value.ValueKind == JsonValueKind.Array))
                builds[item.Name] = item.Value.EnumerateArray().Select(ReadBuild).OfType<AgyBuild>().ToList();

        return new Cache(feeds, builds);
    }

    private static AgentFeed? ReadFeed(AgentKind agent, JsonElement element)
    {
        if (!element.IsObject() || !DateTimeOffset.TryParse(element.Str("fetchedAt"), CultureInfo.InvariantCulture,
                                    DateTimeStyles.RoundtripKind, out var at)
                                || !element.TryGetProperty("versions", out var versions) ||
                                versions.ValueKind != JsonValueKind.Array)
            return null;

        var list = versions.EnumerateArray()
            .Select(item =>
                item.ValueKind == JsonValueKind.String ? SemanticVersion.Parse(item.GetString())?.ToString() : null)
            .OfType<string>()
            .ToList();
        return new AgentFeed(agent, new VersionList(list, SemanticVersion.Parse(element.Str("latest"))?.ToString(),
            SemanticVersion.Parse(element.Str("stable"))?.ToString()), at);
    }

    /// <summary>A remembered build passes the same checks as one just fetched.</summary>
    private static AgyBuild? ReadBuild(JsonElement element)
    {
        return element.IsObject()
            ? FeedParsers.Build(element.Str("version"), element.Str("url"), element.Str("hash"),
                element.Str("kind") == "sha256" ? HashKind.Sha256 : HashKind.Sha512)
            : null;
    }

    private void Save(Cache cache)
    {
        var model = new Dictionary<string, object>
        {
            ["feeds"] = cache.Feeds.ToDictionary(
                entry => AgentKinds.Code(entry.Key),
                entry => new Dictionary<string, object?>
                {
                    ["fetchedAt"] = entry.Value.FetchedAt.ToString("O", CultureInfo.InvariantCulture),
                    ["versions"] = entry.Value.List.Versions,
                    ["latest"] = entry.Value.List.Latest,
                    ["stable"] = entry.Value.List.Stable
                }),
            ["agyBuilds"] = cache.AgyBuilds.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.Select(build => new Dictionary<string, string>
                {
                    ["version"] = build.Version, ["url"] = build.Url, ["hash"] = build.Hash,
                    ["kind"] = build.HashKind == HashKind.Sha256 ? "sha256" : "sha512"
                }).ToList())
        };
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cacheFile)!);
            SharedFile.WriteAllTextAtomic(cacheFile, JsonSerializer.Serialize(model, JsonOptions.Indented));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Without a cache the next opening fetches again.
        }
    }

    private sealed record Cache(
        IReadOnlyDictionary<AgentKind, AgentFeed> Feeds,
        IReadOnlyDictionary<string, IReadOnlyList<AgyBuild>> AgyBuilds);
}