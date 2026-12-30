using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Scan;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Agents.Codex;

/// <summary>
///     Codex's installs: the standalone installer, npm, bun, Homebrew <c>codex</c>, WinGet <c>OpenAI.Codex</c>; the
///     app-server daemon package's version on the side. Versions come from files; its list from its GitHub release tags.
/// </summary>
public sealed class CodexInstallation : IAgentInstallation
{
    public const string Package = "@openai/codex";
    public const string InstallSh = "https://chatgpt.com/codex/install.sh";
    public const string InstallPs1 = "https://chatgpt.com/codex/install.ps1";

    public InstallMethod OwnMethod => InstallMethod.Standalone;

    /// <summary>Codex's script asks for <c>sh</c>.</summary>
    public InstallerScripts Installer { get; } = new(InstallPs1, InstallSh, "sh");

    public string? NpmPackage => Package;

    public string HomebrewCask => "codex";

    public string WinGetId => "OpenAI.Codex";

    public FeedSource Feed { get; } = new FeedSource.GitHubTags("openai/codex", "rust-v");

    public void Scan(ScanContext scan)
    {
        Standalone(scan);
        InstallFinders.Npm(scan, "codex", Package);
        InstallFinders.Bun(scan, "codex", Package);
        InstallFinders.Homebrew(scan, "codex", "codex", HomebrewCask);
        InstallFinders.WinGet(scan, "codex", WinGetId, "codex*.exe");
        var daemon = Path.Combine(scan.Env.CodexHomeOrDefault, "packages", "app-server-daemon", "current",
            "codex-package.json");
        scan.DaemonVersion = VersionFiles.PackageJsonVersion(daemon);
    }

    /// <summary>
    ///     <c>$CODEX_HOME/packages/standalone/current</c> (its codex-package.json has the version), run through
    ///     <c>%LOCALAPPDATA%\Programs\OpenAI\Codex\bin</c> (Windows) or <c>~/.local/bin/codex</c>; older Windows
    ///     installers left only the Programs folder.
    /// </summary>
    private static void Standalone(ScanContext scan)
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
}