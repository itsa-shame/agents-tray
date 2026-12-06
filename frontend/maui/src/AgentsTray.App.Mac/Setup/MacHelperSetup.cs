using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.StatusLine;
using AgentsTray.Core.Services.StatusLine.Editors;
using AgentsTray.Core.Services.StatusLine.Models;
using AgentsTray.Domain.Agents;
using Foundation;
using Microsoft.Extensions.Logging;

namespace AgentsTray.App.Mac.Setup;

/// <summary>
///     Installs what the app needs outside its bundle, at every start, in the background: the helper the bundle carries
///     (<c>Contents/Helpers/agents-tray-cli</c>) goes to <see cref="AppPaths.BinDir" />, a path terminals and the agents'
///     settings files can keep naming when the app is moved or replaced. When that copy was missing or older (the first
///     start, an update), Claude Code's status line, and the Antigravity CLI's when that CLI is installed, are pointed at
///     it (<see cref="StatusLineFile" />: a status line of someone else's stays). A build without the helper inside
///     (Debug)
///     keeps what is installed.
/// </summary>
internal static class MacHelperSetup
{
    public const string HelperName = "agents-tray-cli";

    public static string InstalledPath(AppPaths paths)
    {
        return Path.Combine(paths.BinDir, HelperName);
    }

    public static void Start(AppPaths paths, ILogger logger)
    {
        var bundled = Path.Combine(NSBundle.MainBundle.BundlePath, "Contents", "Helpers", HelperName);
        _ = Task.Run(() => Run(bundled, InstalledPath(paths), logger));
    }

    private static void Run(string bundled, string installed, ILogger logger)
    {
        if (!File.Exists(bundled))
        {
            logger.LogInformation("helper: the bundle has none ({Bundled}); {Installed} {State}", bundled, installed,
                File.Exists(installed) ? "stays" : "is missing");
            return;
        }

        try
        {
            if (!HelperCopy.Refresh(bundled, installed)) return;

            logger.LogInformation("helper: installed {Installed}", installed);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "helper: could not install {Installed}", installed);
            return;
        }

        var statusLines = new StatusLineService(AgentsService.Default(), AppPaths.Default());
        var cli = new TrayCli(Host.Current, installed);
        SetStatusLine(statusLines.FileOf(AgentKind.Claude, cli), logger);
        if (AntigravityInstalled()) SetStatusLine(statusLines.FileOf(AgentKind.Antigravity, cli), logger);
    }

    /// <summary>The CLI's own folder (it writes it at its first run) or its executable.</summary>
    private static bool AntigravityInstalled()
    {
        var antigravity = AgentsService.Default().Antigravity;
        return Directory.Exists(antigravity.Paths.CliDir) || antigravity.FindExecutable() is not null;
    }

    private static void SetStatusLine(StatusLineFile file, ILogger logger)
    {
        try
        {
            switch (file.Install())
            {
                case StatusLineOutcome.Added:
                    logger.LogInformation("helper: status line set in {Settings}", file.SettingsPath);
                    break;
                case StatusLineOutcome.AlreadySet:
                    logger.LogInformation("helper: status line already set in {Settings}", file.SettingsPath);
                    break;
                default:
                    logger.LogInformation("helper: {Settings} has another status line; left it unchanged",
                        file.SettingsPath);
                    break;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            logger.LogError(error, "helper: could not set the status line in {Settings}", file.SettingsPath);
        }
    }
}