using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Core.Services.Installations.Scan;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Installations.Abstractions;

/// <summary>
///     What an agent brings to installing and switching versions: the ways it is installed, where its installs are
///     found and where its versions are listed. The mechanics (running npm, Homebrew, WinGet; reading PATH; fetching a
///     feed) are the feature's own: <see cref="InstallPlans" />, <see cref="InstallScanner" />, <see cref="VersionFeeds" />.
/// </summary>
public interface IAgentInstallation
{
    /// <summary>
    ///     The agent's own installer, the one its documentation recommends: Claude Code's native installer, Codex's
    ///     standalone installer, the Antigravity CLI's install script.
    /// </summary>
    InstallMethod OwnMethod { get; }

    InstallerScripts Installer { get; }

    /// <summary>Its npm package; null when it is not published there.</summary>
    string? NpmPackage { get; }

    string HomebrewCask { get; }

    string WinGetId { get; }

    FeedSource Feed { get; }

    /// <summary>
    ///     Adds every install the agent's documentation knows of to <paramref name="scan" />; the scanner then lists what
    ///     else PATH runs for the agent's command.
    /// </summary>
    void Scan(ScanContext scan);
}