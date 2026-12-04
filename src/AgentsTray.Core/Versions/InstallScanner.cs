using AgentsTray.Core.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Versions;

namespace AgentsTray.Core.Versions;

/// <summary>
///     Finds every install of each agent that its official documentation describes, reading versions from files where
///     the installer leaves them (only the Antigravity CLI's script install and unknown binaries are asked with
///     <c>--version</c>):
///     <list type="bullet">
///         <item>
///             Claude Code: native installer, npm, the old <c>~/.claude/local</c>, Homebrew (<c>claude-code</c>,
///             <c>claude-code@latest</c>), WinGet <c>Anthropic.ClaudeCode</c>, apt / dnf / apk.
///         </item>
///         <item>
///             Codex: standalone installer, npm, bun, Homebrew <c>codex</c>, WinGet <c>OpenAI.Codex</c>; the app-server
///             daemon package's version on the side.
///         </item>
///         <item>Antigravity CLI: install script, Homebrew <c>antigravity-cli</c>, WinGet <c>Google.AntigravityCLI</c>.</item>
///     </list>
///     Anything else PATH runs for the agent's command is listed as <see cref="InstallMethod.Other" />.
/// </summary>
public sealed class InstallScanner(InstallEnvironment env, IVersionProbe probe, IUninstallRegistry registry)
{
    public const string ClaudePackage = "@anthropic-ai/claude-code";
    public const string CodexPackage = "@openai/codex";

    public IReadOnlyList<AgentInstalls> ScanAll()
    {
        return AgentKinds.All.Select(Scan).ToList();
    }

    public AgentInstalls Scan(AgentKind agent)
    {
        var scan = new ScanContext(env, agent, probe, registry);
        var command = AgentLocator.CommandName(agent);
        var onPath = InstallFinders.OnPath(env, command);
        string? daemon = null;
        switch (agent)
        {
            case AgentKind.Claude:
                Claude(scan);
                break;
            case AgentKind.Codex:
                daemon = Codex(scan);
                break;
            default:
                Antigravity(scan);
                break;
        }

        InstallFinders.OthersOnPath(scan, onPath);
        return new AgentInstalls(agent, scan.Installs, onPath.FirstOrDefault()) { DaemonVersion = daemon };
    }

    private static void Claude(ScanContext scan)
    {
        ClaudeNative(scan);
        InstallFinders.Npm(scan, "claude", ClaudePackage);
        ClaudeLegacyLocal(scan);
        InstallFinders.Homebrew(scan, "claude", "claude", "claude-code", "claude-code@latest");
        InstallFinders.WinGet(scan, "claude", "Anthropic.ClaudeCode", "claude*.exe");
        ClaudeSystemPackage(scan);
    }

    /// <summary>
    ///     <c>~/.local/bin/claude</c>: a link into the versions folder (macOS, Linux) or a copy of the current version
    ///     (Windows, told by its file version, else by the kept version of the same size).
    /// </summary>
    private static void ClaudeNative(ScanContext scan)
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

    private static void ClaudeLegacyLocal(ScanContext scan)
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
                PackageId = ClaudePackage
            });
        }
    }

    /// <summary>
    ///     The apt / dnf / apk package: <c>/usr/bin/claude</c> with the package in dpkg's or apk's database, or an rpm
    ///     database present.
    /// </summary>
    private static void ClaudeSystemPackage(ScanContext scan)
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

    /// <returns>The app-server daemon package's version, or null.</returns>
    private static string? Codex(ScanContext scan)
    {
        CodexStandalone(scan);
        InstallFinders.Npm(scan, "codex", CodexPackage);
        InstallFinders.Bun(scan, "codex", CodexPackage);
        InstallFinders.Homebrew(scan, "codex", "codex", "codex");
        InstallFinders.WinGet(scan, "codex", "OpenAI.Codex", "codex*.exe");
        var daemon = Path.Combine(scan.Env.CodexHomeOrDefault, "packages", "app-server-daemon", "current",
            "codex-package.json");
        return VersionFiles.PackageJsonVersion(daemon);
    }

    /// <summary>
    ///     <c>$CODEX_HOME/packages/standalone/current</c> (its codex-package.json has the version), run through
    ///     <c>%LOCALAPPDATA%\Programs\OpenAI\Codex\bin</c> (Windows) or <c>~/.local/bin/codex</c>; older Windows
    ///     installers left only the Programs folder.
    /// </summary>
    private static void CodexStandalone(ScanContext scan)
    {
        var standalone = Path.Combine(scan.Env.CodexHomeOrDefault, "packages", "standalone");
        var current = Path.Combine(standalone, "current");
        var exe = scan.Os == HostOs.Windows ? "codex.exe" : "codex";
        var link = scan.Os == HostOs.Windows
            ? scan.Env.LocalAppData is { } local ? Path.Combine(local, "Programs", "OpenAI", "Codex", "bin", exe) : null
            : Path.Combine(scan.Env.CodexInstallDir ?? scan.Env.LocalBin, exe);
        var inPackage = new[] { Path.Combine(current, "bin", exe), Path.Combine(current, exe) };
        var packaged = InstallFinders.FirstExisting(inPackage);
        var executable = link is not null && File.Exists(link) && (packaged is not null || scan.Os == HostOs.Windows)
            ? link
            : packaged;
        if (executable is null) return;

        var version = VersionFiles.PackageJsonVersion(Path.Combine(current, "codex-package.json"));
        scan.Add(new AgentInstall(scan.Agent, InstallMethod.Standalone, executable, scan.VersionOr(version, executable))
        {
            KeptVersions = InstallFinders.VersionsIn(Path.Combine(standalone, "releases"))
        }, [.. inPackage, link]);
    }

    private static void Antigravity(ScanContext scan)
    {
        var script = scan.Os == HostOs.Windows
            ? scan.Env.LocalAppData is { } local ? Path.Combine(local, "agy", "bin", "agy.exe") : null
            : Path.Combine(scan.Env.LocalBin, "agy");
        if (script is not null && File.Exists(script))
            scan.Add(new AgentInstall(scan.Agent, InstallMethod.Script, script, scan.Probe.Version(scan.Agent, script))
            {
                KeptVersions = InstallFinders.VersionsIn(scan.Env.AgyBackups)
            });

        InstallFinders.Homebrew(scan, "agy", "antigravity", "antigravity-cli");
        InstallFinders.WinGet(scan, "agy", "Google.AntigravityCLI", "*.exe", true);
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