using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentsTray.Core.IO;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Versions;

/// <summary>The versions an agent can be switched to, newest first, with its channels where it has them.</summary>
public sealed record VersionList(IReadOnlyList<string> Versions, string? Latest, string? Stable)
{
    public static readonly VersionList Empty = new([], null, null);

    public bool Equals(VersionList? other)
    {
        return other is not null && Versions.SequenceEqual(other.Versions) && Latest == other.Latest &&
               Stable == other.Stable;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Versions.Count, Latest, Stable);
    }
}

public enum HashKind
{
    Sha256,
    Sha512
}

/// <summary>A downloadable Antigravity CLI binary: its version, where it is and its hash (lower-case hex).</summary>
public sealed record AgyBuild(string Version, string Url, string Hash, HashKind HashKind);

/// <summary>
///     Reads the public feeds the versions page uses: the npm registry (Claude Code), GitHub tag refs (Codex), the
///     Antigravity CLI's update manifest and the winget-pkgs manifests of it (its older builds). Every value is checked:
///     versions must be versions, downloads must be https on Google's storage host, hashes hex.
/// </summary>
public static partial class FeedParsers
{
    /// <summary>Where Antigravity CLI builds may come from.</summary>
    public const string AgyDownloadHost = "storage.googleapis.com";

    /// <summary>An npm document (full or abbreviated): its release versions and the <c>latest</c> / <c>stable</c> tags.</summary>
    public static VersionList Npm(string json)
    {
        using var document = Parse(json);
        var root = document.RootElement;
        if (!root.TryGetProperty("versions", out var versions) || versions.ValueKind != JsonValueKind.Object)
            throw new FormatException("The npm registry answered without a version list.");

        var tags = root.Obj("dist-tags");
        return new VersionList(
            Releases(versions.EnumerateObject().Select(property => property.Name)),
            Release(tags?.Str("latest")),
            Release(tags?.Str("stable")));
    }

    /// <summary>GitHub's <c>git/matching-refs/tags/&lt;prefix&gt;</c>: the releases tagged <c>&lt;prefix&gt;X.Y.Z</c>.</summary>
    public static VersionList GitHubTags(string json, string prefix)
    {
        using var document = Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new FormatException("GitHub answered without a tag list.");

        var names = document.RootElement.EnumerateArray()
            .Select(item => item.Str("ref"))
            .OfType<string>()
            .Select(reference => reference.StartsWith("refs/tags/" + prefix, StringComparison.Ordinal)
                ? reference[("refs/tags/" + prefix).Length..]
                : null)
            .OfType<string>()
            .Where(name => PlainRelease().IsMatch(name));
        var releases = Releases(names);
        return new VersionList(releases, releases.FirstOrDefault(), null);
    }

    /// <summary>The Antigravity CLI's update manifest: <c>{"version", "url", "sha512"}</c> of its latest build.</summary>
    public static AgyBuild AgyManifest(string json)
    {
        using var document = Parse(json);
        var root = document.RootElement;
        return Build(root.Str("version"), root.Str("url"), root.Str("sha512"), HashKind.Sha512)
               ?? throw new FormatException("The Antigravity CLI's manifest is not one this app understands.");
    }

    /// <summary>A GitHub contents listing of winget-pkgs' <c>manifests/g/Google/AntigravityCLI</c>: one folder per version.</summary>
    public static VersionList WinGetListing(string json)
    {
        using var document = Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new FormatException("GitHub answered without a folder listing.");

        var releases = Releases(document.RootElement.EnumerateArray()
            .Where(item => item.Str("type") == "dir")
            .Select(item => item.Str("name"))
            .OfType<string>());
        return new VersionList(releases, releases.FirstOrDefault(), null);
    }

    /// <summary>A winget installer manifest's build for one architecture (<c>x64</c>, <c>arm64</c>); null when it has none.</summary>
    public static AgyBuild? WinGetInstaller(string yaml, string version, string architecture)
    {
        string? current = null;
        string? url = null;
        foreach (var raw in yaml.ReplaceLineEndings("\n").Split('\n'))
        {
            var line = raw.Trim().TrimStart('-').Trim();
            if (Field(line, "Architecture") is { } arch)
            {
                current = arch;
                url = null;
            }
            else if (current == architecture && Field(line, "InstallerUrl") is { } found)
            {
                url = found;
            }
            else if (current == architecture && url is not null && Field(line, "InstallerSha256") is { } hash)
            {
                return Build(version, url, hash, HashKind.Sha256);
            }
        }

        return null;
    }

    /// <summary>The manifest's platform name, as the install script builds it; null where agy has no build.</summary>
    public static string? AgyPlatform(HostOs os, Architecture architecture, bool musl = false)
    {
        var arch = architecture switch
        {
            Architecture.X64 => "amd64",
            Architecture.Arm64 => "arm64",
            _ => null
        };
        if (arch is null) return null;

        return os switch
        {
            HostOs.Windows => "windows_" + arch,
            HostOs.MacOS => "darwin_" + arch,
            _ => musl ? $"linux_{arch}_musl" : "linux_" + arch
        };
    }

    /// <summary>The architecture names winget manifests use.</summary>
    public static string? WinGetArchitecture(Architecture architecture)
    {
        return architecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            _ => null
        };
    }

    /// <summary>A build whose version, https URL on Google's storage host and hex hash all check out; else null.</summary>
    internal static AgyBuild? Build(string? version, string? url, string? hash, HashKind kind)
    {
        var release = Release(version);
        if (release is null || hash is null || !Hex().IsMatch(hash)
            || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            uri.Host != AgyDownloadHost)
            return null;

        return new AgyBuild(release, uri.AbsoluteUri, hash.ToLowerInvariant(), kind);
    }

    private static string? Field(string line, string name)
    {
        return line.StartsWith(name + ":", StringComparison.Ordinal)
            ? line[(name.Length + 1)..].Trim().Trim('"', '\'')
            : null;
    }

    private static IReadOnlyList<string> Releases(IEnumerable<string> names)
    {
        return names.Select(SemanticVersion.Parse)
            .OfType<SemanticVersion>()
            .Where(version => version.IsRelease)
            .Distinct()
            .OrderDescending()
            .Select(version => version.ToString())
            .ToList();
    }

    private static string? Release(string? text)
    {
        return SemanticVersion.Parse(text) is { IsRelease: true } version ? version.ToString() : null;
    }

    private static JsonDocument Parse(string json)
    {
        return JsonRead.TryParse(json) ?? throw new FormatException("The answer is not JSON.");
    }

    [GeneratedRegex(@"^\d+\.\d+\.\d+$")]
    private static partial Regex PlainRelease();

    [GeneratedRegex("^[0-9A-Fa-f]+$")]
    private static partial Regex Hex();
}