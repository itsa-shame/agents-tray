using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Scan;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Core.Services.Agents.Claude;

/// <summary>
///     Claude Code's installs: the native installer, npm, the old <c>~/.claude/local</c>, Homebrew (<c>claude-code</c>,
///     <c>claude-code@latest</c>), WinGet <c>Anthropic.ClaudeCode</c>, apt / dnf / apk. Versions come from files; its
///     list from the npm registry.
/// </summary>
public sealed class ClaudeInstallation : IAgentInstallation
{
    public const string Package = "@anthropic-ai/claude-code";
    public const string InstallSh = "https://claude.ai/install.sh";
    public const string InstallPs1 = "https://claude.ai/install.ps1";

    public InstallMethod OwnMethod => InstallMethod.Native;

    public InstallerScripts Installer { get; } = new(InstallPs1, InstallSh, "bash");

    public string? NpmPackage => Package;

    public string HomebrewCask => "claude-code";

    public string WinGetId => "Anthropic.ClaudeCode";

    public FeedSource Feed { get; } = new FeedSource.Npm(Package);

    public void Scan(ScanContext scan)
    {
        Native(scan);
        InstallFinders.Npm(scan, "claude", Package);
        LegacyLocal(scan);
        InstallFinders.Homebrew(scan, "claude", "claude", "claude-code", "claude-code@latest");
        InstallFinders.WinGet(scan, "claude", WinGetId, "claude*.exe");
        SystemPackage(scan);
    }

    /// <summary>
    ///     <c>~/.local/bin/claude</c>: a link into the versions folder (macOS, Linux) or a copy of the current version
    ///     (Windows, told by its file version, else by the kept version of the same size).
    /// </summary>
    private static void Native(ScanContext scan)
    {
        var launcher =
            InstallFinders.FirstExisting(Path.Combine(scan.Env.LocalBin,
                scan.Os == HostOs.Windows ? "claude.exe" : "claude"));
        if (launcher is null) return;

        var versions = Path.Combine(scan.Env.DataHome, "claude", "versions");
        var kept = InstallFinders.VersionsIn(versions);
        var version = LinkedVersion(launcher) ??
                      VersionFiles.ExecutableFileVersion(launcher) ?? SameSize(launcher, versions, kept);
        scan.Add(new AgentInstall(scan.Agent, InstallMethod.Native, launcher, scan.VersionOr(version, launcher))
            { KeptVersions = kept });
    }

    private static void LegacyLocal(ScanContext scan)
    {
        var local = Path.Combine(scan.Env.Home, ".claude", "local");
        var executable = InstallFinders.FirstExisting(scan.Os == HostOs.Windows
            ? [Path.Combine(local, "claude.cmd"), Path.Combine(local, "claude.exe")]
            : [Path.Combine(local, "claude")]);
        if (executable is not null)
        {
            var manifest = Path.Combine(local, "node_modules", "@anthropic-ai", "claude-code", "package.json");
            scan.Add(new AgentInstall(scan.Agent, InstallMethod.LegacyLocal, executable,
                scan.VersionOr(VersionFiles.PackageJsonVersion(manifest), executable))
            {
                PackageId = Package
            });
        }
    }

    /// <summary>
    ///     The apt / dnf / apk package: <c>/usr/bin/claude</c> with the package in dpkg's or apk's database, or an rpm
    ///     database present.
    /// </summary>
    private static void SystemPackage(ScanContext scan)
    {
        if (scan.Os != HostOs.Linux) return;

        var executable = scan.Env.System("usr", "bin", "claude");
        if (!File.Exists(executable) || scan.Owns(executable)) return;

        var version = VersionFiles.TryRead(scan.Env.System("var", "lib", "dpkg", "status")) is { } status
            ? VersionFiles.DpkgVersion(status, "claude-code")
            : null;
        version ??= VersionFiles.TryRead(scan.Env.System("lib", "apk", "db", "installed")) is { } apk
            ? VersionFiles.ApkVersion(apk, "claude-code")
            : null;
        var rpm = Directory.Exists(scan.Env.System("var", "lib", "rpm")) ||
                  Directory.Exists(scan.Env.System("usr", "lib", "sysimage", "rpm"));
        if (version is not null || rpm)
            scan.Add(new AgentInstall(scan.Agent, InstallMethod.SystemPackage, executable,
                scan.VersionOr(version, executable)) { PackageId = "claude-code" });
    }

    /// <summary>The version a link into Claude's versions folder points at (macOS, Linux).</summary>
    private static string? LinkedVersion(string launcher)
    {
        try
        {
            return new FileInfo(launcher).LinkTarget is { } target
                ? SemanticVersion.Parse(Path.GetFileName(target))?.ToString()
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The kept version whose file has the launcher's size (the launcher is a copy of it); the newest on a tie.</summary>
    private static string? SameSize(string launcher, string versions, IReadOnlyList<string> kept)
    {
        try
        {
            var size = new FileInfo(launcher).Length;
            return kept.FirstOrDefault(version =>
                new FileInfo(Path.Combine(versions, version)) is { Exists: true } file && file.Length == size);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}