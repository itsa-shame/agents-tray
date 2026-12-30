using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Claude.Models;

namespace AgentsToolkit.Sandbox.Services.Claude;

/// <summary>
///     <c>claude install [stable|latest|&lt;version&gt;]</c>, as the native installer script runs it on the binary it
///     downloaded and as a switch runs it on the launcher: without a target, or with the binary's own version, the binary
///     installs itself; otherwise it resolves the channel (<c>downloads.claude.ai/claude-code-releases/{latest,stable}</c>),
///     fetches the version's manifest and binary into <c>~/.claude/downloads</c>, checks its sha256 and installs that. The
///     build is kept as <c>~/.local/share/claude/versions/&lt;version&gt;</c> and the launcher <c>~/.local/bin/claude</c> is
///     a copy of it on Windows (a running launcher is moved aside), a link to it elsewhere. It prints nothing: the
///     <c>install</c> command reports the result, the background updater keeps quiet.
/// </summary>
public sealed class ClaudeInstaller(Cloud cloud, string home)
{
    public string Launcher => Path.Combine(home, ".local", "bin", ExecutableName);

    public string VersionsDir => Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data &&
                                              Path.IsPathFullyQualified(data)
        ? data
        : Path.Combine(home, ".local", "share"), "claude", "versions");

    private static string ExecutableName => Host.Current == HostOs.Windows ? "claude.exe" : "claude";

    public const string Releases = "https://downloads.claude.ai/claude-code-releases";
    public const int Failed = 1;

    /// <summary>The platform name of the release paths: <c>win32-x64</c>, <c>linux-arm64</c>, <c>darwin-arm64</c>…</summary>
    public static string Platform()
    {
        var os = Host.Current switch
        {
            HostOs.Windows => "win32",
            HostOs.MacOS => "darwin",
            _ => "linux"
        };
        return $"{os}-{(RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "arm64" : "x64")}";
    }

    /// <summary>Installs <paramref name="target" /> (this build when it is empty or this build's version).</summary>
    public async Task<ClaudeInstallResult> InstallAsync(string ownVersion, string? target)
    {
        var version = target is null or "" ? ownVersion : await ResolveAsync(target);
        if (version is null) return ClaudeInstallResult.Failed($"Could not resolve the version for '{target}'.");

        var own = Environment.ProcessPath ?? throw new InvalidOperationException("No executable path.");
        var (source, error) = version == ownVersion ? (own, (string?)null) : await DownloadAsync(version);
        if (source is null) return ClaudeInstallResult.Failed(error ?? "Could not download Claude Code.");

        try
        {
            Place(source, version);
            return ClaudeInstallResult.Done(version);
        }
        finally
        {
            if (source != own) SharedFile.TryDelete(source);
        }
    }

    /// <summary>A channel's version (<c>latest</c>, <c>stable</c>) from the release bucket; a version as it is.</summary>
    public async Task<string?> ResolveAsync(string target)
    {
        return target is "latest" or "stable" ? await Download.TextAsync(cloud, $"{Releases}/{target}") : target;
    }

    /// <summary>The version's binary for this platform, checked against its manifest; else why not.</summary>
    private async Task<(string? File, string? Error)> DownloadAsync(string version)
    {
        var platform = Platform();
        var manifest = await Download.TextAsync(cloud, $"{Releases}/{version}/manifest.json");
        var checksum = manifest is null
            ? null
            : JsonNode.Parse(manifest)?["platforms"]?[platform]?["checksum"]?.GetValue<string>();
        if (checksum is null) return (null, $"No Claude Code {version} for {platform}.");

        var suffix = Host.Current == HostOs.Windows ? ".exe" : "";
        var file = Path.Combine(home, ".claude", "downloads", $"claude-{version}-{platform}{suffix}");
        if (!await Download.ToFileAsync(cloud, $"{Releases}/{version}/{platform}/{ExecutableName}", file))
            return (null, $"Could not download Claude Code {version}.");

        if (string.Equals(ExecutableFile.Sha256(file), checksum, StringComparison.OrdinalIgnoreCase)) return (file, null);

        SharedFile.TryDelete(file);
        return (null, "Checksum verification failed.");
    }

    private void Place(string source, string version)
    {
        var kept = Path.Combine(VersionsDir, version);
        if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(kept), StringComparison.OrdinalIgnoreCase))
            ExecutableFile.Replace(source, kept);

        if (Host.Current == HostOs.Windows)
        {
            ExecutableFile.Replace(kept, Launcher);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Launcher)!);
        if (File.Exists(Launcher) || new FileInfo(Launcher).LinkTarget is not null) File.Delete(Launcher);
        File.CreateSymbolicLink(Launcher, kept);
    }
}
