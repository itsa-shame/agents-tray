using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Scan;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Agents.Antigravity;

/// <summary>
///     The Antigravity CLI's installs: the install script, Homebrew <c>antigravity-cli</c>, WinGet
///     <c>Google.AntigravityCLI</c>. The script's binary is asked with <c>--version</c> (it leaves no version file); its
///     list comes from its update manifest. Not on npm.
/// </summary>
public sealed class AgyInstallation : IAgentInstallation
{
    public const string InstallSh = "https://antigravity.google/cli/install.sh";
    public const string InstallPs1 = "https://antigravity.google/cli/install.ps1";

    public InstallMethod OwnMethod => InstallMethod.Script;

    public InstallerScripts Installer { get; } = new(InstallPs1, InstallSh, "bash");

    public string? NpmPackage => null;

    public string HomebrewCask => "antigravity-cli";

    public string WinGetId => "Google.AntigravityCLI";

    public FeedSource Feed { get; } = new FeedSource.AgyManifest();

    public void Scan(ScanContext scan)
    {
        var script = scan.Os == HostOs.Windows
            ? scan.Env.LocalAppData is { } local ? Path.Combine(local, "agy", "bin", "agy.exe") : null
            : Path.Combine(scan.Env.LocalBin, "agy");
        if (script is not null && File.Exists(script))
            scan.Add(new AgentInstall(scan.Agent, InstallMethod.Script, script, scan.Probe.Version(scan.Agent, script))
            {
                KeptVersions = InstallFinders.VersionsIn(scan.Env.AgyBackups)
            });

        InstallFinders.Homebrew(scan, "agy", "antigravity", HomebrewCask);
        InstallFinders.WinGet(scan, "agy", WinGetId, "*.exe", true);
    }
}