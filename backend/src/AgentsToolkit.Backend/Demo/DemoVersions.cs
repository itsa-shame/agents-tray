using System.Globalization;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Backend.Demo;

/// <summary>
///     Made-up installs, freezes and version lists for the versions page in screenshots: neutral paths, nothing
///     scanned or fetched.
/// </summary>
public static class DemoVersions
{
    public static VersionsSnapshot Snapshot(HostOs os, string home)
    {
        var windows = os == HostOs.Windows;

        string Path(params string[] parts)
        {
            return windows ? string.Join('\\', [home, .. parts]) : string.Join('/', [home, .. parts]);
        }

        var localBin = windows ? Path(".local", "bin", "claude.exe") : Path(".local", "bin", "claude");
        var claudeNative = new AgentInstall(AgentKind.Claude, InstallMethod.Native, localBin, "2.1.332")
            { KeptVersions = ["2.1.332", "2.1.331", "2.1.330"] };
        var claudeOther = os switch
        {
            HostOs.Windows => new AgentInstall(AgentKind.Claude, InstallMethod.Npm,
                Path("AppData", "Roaming", "npm", "claude.cmd"), "2.1.326")
            {
                PackageId = ClaudeInstallation.Package
            },
            HostOs.MacOS => new AgentInstall(AgentKind.Claude, InstallMethod.Homebrew, "/opt/homebrew/bin/claude",
                "2.1.326") { PackageId = "claude-code" },
            _ => new AgentInstall(AgentKind.Claude, InstallMethod.Npm, "/usr/local/bin/claude", "2.1.326")
                { PackageId = ClaudeInstallation.Package }
        };
        var codex = new AgentInstall(AgentKind.Codex, InstallMethod.Standalone,
            windows
                ? Path("AppData", "Local", "Programs", "OpenAI", "Codex", "bin", "codex.exe")
                : Path(".local", "bin", "codex"), "0.172.0")
        {
            KeptVersions = ["0.172.0", "0.171.0"]
        };
        var agy = new AgentInstall(AgentKind.Antigravity, InstallMethod.Script,
            windows ? Path("AppData", "Local", "agy", "bin", "agy.exe") : Path(".local", "bin", "agy"), "1.5.19")
        {
            KeptVersions = ["1.5.18"]
        };
        var claudeSettings = Path(".claude", "settings.json");
        var codexConfig = Path(".codex", "config.toml");
        return new VersionsSnapshot(
            [
                new AgentInstalls(AgentKind.Claude, [claudeNative, claudeOther], claudeNative.Executable),
                new AgentInstalls(AgentKind.Codex, [codex], codex.Executable) { DaemonVersion = "0.172.0" },
                new AgentInstalls(AgentKind.Antigravity, [agy], agy.Executable)
            ],
            new Dictionary<AgentKind, FreezeState>
            {
                [AgentKind.Claude] = new(true, [claudeSettings]),
                [AgentKind.Codex] = new(false, [codexConfig]),
                [AgentKind.Antigravity] = new(false, [windows ? @"HKCU\Environment" : Path(".zprofile")])
            });
    }

    /// <summary>
    ///     The made-up user's machine as the plans read it: their home and known folders, an empty PATH, so no plan names a
    ///     folder of the machine the screenshots are made on.
    /// </summary>
    public static InstallEnvironment Environment(HostOs os, string home)
    {
        var windows = os == HostOs.Windows;
        return new InstallEnvironment(os, home,
            windows ? $@"{home}\AppData\Local" : null,
            windows ? $@"{home}\AppData\Roaming" : null,
            windows ? @"C:\Program Files" : null,
            []);
    }

    public static AgentFeed Feed(AgentKind agent, DateTimeOffset now)
    {
        return agent switch
        {
            AgentKind.Codex => new AgentFeed(agent, new VersionList(Range(172, 165, "0.{0}.0"), "0.172.0", null), now),
            AgentKind.Antigravity => new AgentFeed(agent, new VersionList(Range(19, 10, "1.5.{0}"), "1.5.19", null),
                now),
            _ => new AgentFeed(agent, new VersionList(Range(332, 320, "2.1.{0}"), "2.1.332", "2.1.326"), now)
        };
    }

    private static IReadOnlyList<string> Range(int from, int to, string format)
    {
        return Enumerable.Range(to, from - to + 1).Reverse()
            .Select(number => string.Format(CultureInfo.InvariantCulture, format, number))
            .ToList();
    }
}