using System.Text.RegularExpressions;
using AgentsToolkit.Domain.Versions;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Services.WinGet.Models;

namespace AgentsToolkit.Sandbox.Services.WinGet;

/// <summary>
///     WinGet's community source as the client reads it from its CDN (<c>https://cdn.winget.microsoft.com/cache</c>): a
///     package's version list (<c>packages/&lt;id&gt;/versionData.mszyml</c>: each version and its manifest's path) and the
///     version's merged manifest. The real source first syncs an index package (<c>source2.msix</c>) and serves the
///     version list compressed; the hub serves both lists as plain YAML and has no index.
/// </summary>
public sealed class WinGetSource(Cloud cloud)
{
    public static IReadOnlyDictionary<string, string> Headers { get; } =
        new Dictionary<string, string> { ["user-agent"] = UserAgent };

    public const string Cdn = "https://cdn.winget.microsoft.com/cache";
    public const string UserAgent =
        "winget-cli WindowsPackageManager/1.12.350 DesktopAppInstaller/Microsoft.DesktopAppInstaller v1.27.350.0";
    private static readonly Regex VersionLine = new(@"^\s*-?\s*v:\s*(\S+)\s*$");
    private static readonly Regex PathLine = new(@"^\s*-?\s*rP:\s*(\S+)\s*$");

    /// <summary>The manifest of <paramref name="version" /> (the newest when null); null when the source has none.</summary>
    public async Task<WinGetManifest?> ManifestAsync(string id, string? version)
    {
        var data = await Download.TextAsync(cloud, $"{Cdn}/packages/{id}/versionData.mszyml", Headers);
        if (data is null) return null;

        var path = Pick(Versions(data), version);
        if (path is null) return null;

        var yaml = await Download.TextAsync(cloud, $"{Cdn}/{path}", Headers);
        return yaml is null ? null : WinGetManifest.Parse(yaml);
    }

    /// <summary>The <c>vD</c> entries of a version list: each <c>v</c> with its <c>rP</c>.</summary>
    public static IReadOnlyList<(string Version, string Path)> Versions(string yaml)
    {
        var found = new List<(string, string)>();
        string? version = null;
        foreach (var line in yaml.ReplaceLineEndings("\n").Split('\n'))
        {
            if (VersionLine.Match(line) is { Success: true } v) version = v.Groups[1].Value.Trim('"', '\'');
            else if (PathLine.Match(line) is { Success: true } p && version is not null)
                found.Add((version, p.Groups[1].Value.Trim('"', '\'')));
        }

        return found;
    }

    /// <summary>The manifest path of <paramref name="version" />, or of the newest version when it is null.</summary>
    public static string? Pick(IReadOnlyList<(string Version, string Path)> versions, string? version)
    {
        return version is null
            ? versions.OrderByDescending(entry => SemanticVersion.Parse(entry.Version))
                .Select(entry => entry.Path).FirstOrDefault()
            : versions.Where(entry => entry.Version == version).Select(entry => entry.Path).FirstOrDefault();
    }
}
