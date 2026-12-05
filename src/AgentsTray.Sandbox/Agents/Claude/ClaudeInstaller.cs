using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Agents.Claude;

/// <summary>
///     <c>claude install [stable|latest|&lt;version&gt;]</c>, as the native installer script runs it on the binary it
///     downloaded and as a switch runs it on the launcher: without a target, or with the binary's own version, the binary
///     installs itself; otherwise it resolves the channel (<c>downloads.claude.ai/claude-code-releases/{latest,stable}</c>),
///     fetches the version's manifest and binary into <c>~/.claude/downloads</c>, checks its sha256 and installs that. The
///     build is kept as <c>~/.local/share/claude/versions/&lt;version&gt;</c> and the launcher <c>~/.local/bin/claude</c> is
///     a copy of it on Windows (a running launcher is moved aside), a link to it elsewhere.
/// </summary>
public sealed class ClaudeInstaller(Cloud cloud, string home)
{
    public const string Releases = "https://downloads.claude.ai/claude-code-releases";
    public const int Failed = 1;

    public string Launcher => Path.Combine(home, ".local", "bin", OperatingSystem.IsWindows() ? "claude.exe" : "claude");

    public string VersionsDir => Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data &&
                                              Path.IsPathFullyQualified(data)
        ? data
        : Path.Combine(home, ".local", "share"), "claude", "versions");

    /// <summary>The platform name of the release paths: <c>win32-x64</c>, <c>linux-arm64</c>, <c>darwin-arm64</c>…</summary>
    public static string Platform()
    {
        var os = OperatingSystem.IsWindows() ? "win32" : OperatingSystem.IsMacOS() ? "darwin" : "linux";
        return $"{os}-{(RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "arm64" : "x64")}";
    }

    /// <param name="output">Where the success line goes (the updater installs quietly).</param>
    public async Task<int> RunAsync(string ownVersion, string? target, TextWriter? output = null)
    {
        var version = target is null or "" ? ownVersion : await ResolveAsync(target);
        if (version is null)
        {
            Console.Error.WriteLine($"Could not resolve the version for '{target}'.");
            return Failed;
        }

        var own = Environment.ProcessPath ?? throw new InvalidOperationException("No executable path.");
        var source = version == ownVersion ? own : await DownloadAsync(version);
        if (source is null) return Failed;

        try
        {
            Place(source, version);
            (output ?? Console.Out).WriteLine($"✔ Claude Code successfully installed!  Version: {version}  Location: {Launcher}");
            return 0;
        }
        finally
        {
            if (source != own) ExecutableFile.TryDelete(source);
        }
    }

    /// <summary>A channel's version (<c>latest</c>, <c>stable</c>) from the release bucket; a version as it is.</summary>
    public async Task<string?> ResolveAsync(string target)
    {
        return target is "latest" or "stable" ? await Download.TextAsync(cloud, $"{Releases}/{target}") : target;
    }

    /// <summary>The version's binary for this platform, checked against its manifest; null (with the reason) on failure.</summary>
    private async Task<string?> DownloadAsync(string version)
    {
        var platform = Platform();
        var manifest = await Download.TextAsync(cloud, $"{Releases}/{version}/manifest.json");
        var checksum = manifest is null ? null : JsonNode.Parse(manifest)?["platforms"]?[platform]?["checksum"]?.GetValue<string>();
        if (checksum is null)
        {
            Console.Error.WriteLine($"No Claude Code {version} for {platform}.");
            return null;
        }

        var exe = OperatingSystem.IsWindows() ? "claude.exe" : "claude";
        var file = Path.Combine(home, ".claude", "downloads", $"claude-{version}-{platform}{(OperatingSystem.IsWindows() ? ".exe" : "")}");
        if (!await Download.ToFileAsync(cloud, $"{Releases}/{version}/{platform}/{exe}", file))
        {
            Console.Error.WriteLine($"Could not download Claude Code {version}.");
            return null;
        }

        if (!string.Equals(ExecutableFile.Sha256(file), checksum, StringComparison.OrdinalIgnoreCase))
        {
            ExecutableFile.TryDelete(file);
            Console.Error.WriteLine("Checksum verification failed.");
            return null;
        }

        return file;
    }

    private void Place(string source, string version)
    {
        var kept = Path.Combine(VersionsDir, version);
        if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(kept), StringComparison.OrdinalIgnoreCase))
            ExecutableFile.Replace(source, kept);

        if (OperatingSystem.IsWindows())
        {
            ExecutableFile.Replace(kept, Launcher);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Launcher)!);
        if (File.Exists(Launcher) || new FileInfo(Launcher).LinkTarget is not null) File.Delete(Launcher);
        File.CreateSymbolicLink(Launcher, kept);
    }
}
