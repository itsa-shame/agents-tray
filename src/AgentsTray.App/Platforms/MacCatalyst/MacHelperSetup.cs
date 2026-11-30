using AgentsTray.Core.Agents;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Settings;
using Foundation;

namespace AgentsTray.App.Mac;

/// <summary>
/// Installs what the app needs outside its bundle, at every start, in the background: the helper the bundle carries
/// (<c>Contents/Helpers/agents-tray-cli</c>) goes to <see cref="AppPaths.BinDir"/>, a path terminals and the agents'
/// settings files can keep naming when the app is moved or replaced. When that copy was missing or older (the first
/// start, an update), Claude Code's status line, and the Antigravity CLI's when that CLI is installed, are pointed at
/// it (<see cref="StatusLineFile"/>: a status line of someone else's stays). A build without the helper inside (Debug)
/// keeps what is installed.
/// </summary>
internal static class MacHelperSetup
{
    public const string HelperName = "agents-tray-cli";

    public static string InstalledPath(AppPaths paths) => Path.Combine(paths.BinDir, HelperName);

    public static void Start(AppPaths paths, FileLog log)
    {
        var bundled = Path.Combine(NSBundle.MainBundle.BundlePath, "Contents", "Helpers", HelperName);
        _ = Task.Run(() => Run(bundled, InstalledPath(paths), log));
    }

    private static void Run(string bundled, string installed, FileLog log)
    {
        if (!File.Exists(bundled))
        {
            log.Info($"helper: the bundle has none ({bundled}); {installed} {(File.Exists(installed) ? "stays" : "is missing")}");
            return;
        }

        try
        {
            if (!HelperCopy.Refresh(bundled, installed))
            {
                return;
            }

            log.Info("helper: installed " + installed);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Error("helper: could not install " + installed, error);
            return;
        }

        SetStatusLine(StatusLineFile.For(AgentKind.Claude, installed), log);
        if (AntigravityInstalled())
        {
            SetStatusLine(StatusLineFile.For(AgentKind.Antigravity, installed), log);
        }
    }

    /// <summary>The CLI's own folder (it writes it at its first run) or its executable.</summary>
    private static bool AntigravityInstalled() =>
        Directory.Exists(AntigravityPaths.Default().CliDir) || AgentLocator.FindDefault(AgentKind.Antigravity) is not null;

    private static void SetStatusLine(StatusLineFile file, FileLog log)
    {
        try
        {
            var outcome = file.Install();
            log.Info(outcome switch
            {
                StatusLineOutcome.Added => $"helper: status line set in {file.SettingsPath}",
                StatusLineOutcome.AlreadySet => $"helper: status line already set in {file.SettingsPath}",
                _ => $"helper: {file.SettingsPath} has another status line; left it unchanged",
            });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            log.Error("helper: could not set the status line in " + file.SettingsPath, error);
        }
    }
}
