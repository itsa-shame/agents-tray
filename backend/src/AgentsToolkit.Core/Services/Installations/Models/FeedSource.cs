using AgentsToolkit.Core.Services.Installations.Feeds;

namespace AgentsToolkit.Core.Services.Installations.Models;

/// <summary>Where an agent's versions are listed (<see cref="VersionFeeds" /> fetches each kind).</summary>
public abstract record FeedSource
{
    /// <summary>The npm registry's versions of a package, with its <c>latest</c> and <c>stable</c> channels.</summary>
    public sealed record Npm(string Package) : FeedSource;

    /// <summary>A GitHub repository's tags that start with <paramref name="Prefix" /> (the rest is the version).</summary>
    public sealed record GitHubTags(string Repository, string Prefix) : FeedSource;

    /// <summary>
    ///     The Antigravity CLI's update manifest (the latest build) and, on Windows, winget-pkgs (every build since
    ///     1.0.0).
    /// </summary>
    public sealed record AgyManifest : FeedSource;
}