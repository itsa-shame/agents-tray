using System.Runtime.InteropServices;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.IO;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Versions;

/// <summary>
///     The versions feature wired to this machine, shared by the app and the CLI: the scanner with the cached
///     <c>--version</c> probe and WinGet's registry entries, the feeds, the update freeze over Claude's settings, every
///     Codex folder and the user's environment, and the tools a switch needs.
/// </summary>
public sealed class AgentVersions
{
    private readonly AppPaths _paths;

    public AgentVersions(AppPaths paths, Func<IReadOnlyList<Account>> accounts, IHttpText http)
    {
        _paths = paths;
        Os = Host.Current;
        Environment = InstallEnvironment.Default(paths.AgyBackupsDir);
        Scanner = new InstallScanner(Environment,
            new CachedVersionProbe(new ProcessCommandRunner(TimeSpan.FromSeconds(10)), paths.VersionProbesFile),
            new WindowsUninstallRegistry());
        Feeds = new VersionFeeds(http, paths.VersionFeedsFile, Os, RuntimeInformation.OSArchitecture, IsMusl(),
            () => DateTimeOffset.UtcNow);
        Freeze = new UpdateFreeze(ClaudePaths.Default().SettingsFile, () => CodexHomes(accounts()),
            UserEnvironments.For(Os, Host.HomeDirectory()),
            () => DateTime.Now);
        Swap = new AgyBinarySwap(paths.AgyBackupsDir, Os);
    }

    public HostOs Os { get; }

    public InstallEnvironment Environment { get; }

    public InstallScanner Scanner { get; }

    public VersionFeeds Feeds { get; }

    public UpdateFreeze Freeze { get; }

    public AgyBinarySwap Swap { get; }

    public string StagingDir => _paths.VersionStagingDir;

    /// <summary>The main Codex folder and every Codex subscription's.</summary>
    public IReadOnlyList<string> CodexHomes(IReadOnlyList<Account> accounts)
    {
        return
        [
            CodexPaths.Default().Home, .. accounts.Where(account => account.Agent == AgentKind.Codex && !account.IsMain)
                .Select(account => _paths.CodexHomeFor(account.Id))
        ];
    }

    /// <summary>
    ///     A tool a switch runs (npm, bun, winget): beside the install first (npm next to node), then PATH and the usual
    ///     folders.
    /// </summary>
    public string? FindTool(string tool, string? near)
    {
        return ToolFinder.Find(Environment, tool, near);
    }

    /// <summary>The install the tray runs for the agent: the chosen one while it still exists, else the default.</summary>
    public static AgentInstall? Chosen(AgentInstalls installs, AppConfig config)
    {
        return installs.Find(config.Versions.For(installs.Agent).Install) ?? installs.Default;
    }

    private static bool IsMusl()
    {
        try
        {
            return OperatingSystem.IsLinux() && Directory.Exists("/lib") &&
                   Directory.EnumerateFiles("/lib", "ld-musl-*").Any();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

/// <summary>Finds a tool's executable by name, the way a terminal would, plus the places a GUI app's short PATH misses.</summary>
public static class ToolFinder
{
    public static string? Find(InstallEnvironment env, string tool, string? near)
    {
        var folders = new List<string>();
        if (near is not null && Path.GetDirectoryName(near) is { } beside) folders.Add(beside);

        folders.AddRange(env.PathEntries);
        if (env.Os == HostOs.Windows)
            folders.AddRange(new[]
            {
                env.ProgramFiles is { } programs ? Path.Combine(programs, "nodejs") : null,
                env.LocalAppData is { } local ? Path.Combine(local, "Microsoft", "WindowsApps") : null,
                Path.Combine(env.Home, ".bun", "bin")
            }.OfType<string>());
        else
            folders.AddRange([
                .. env.BrewPrefixes.Select(prefix => Path.Combine(prefix, "bin")), env.System("usr", "bin"),
                Path.Combine(env.Home, ".bun", "bin"), Path.Combine(env.Home, ".npm-global", "bin")
            ]);

        return folders
            .SelectMany(folder => InstallFinders.CommandFiles(env.Os, tool).Select(file => Path.Combine(folder, file)))
            .FirstOrDefault(File.Exists);
    }
}