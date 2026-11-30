using AgentsTray.Core.Agents;
using AgentsTray.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli;

/// <summary>
///     Adds or removes this helper as the status-line command of Claude Code (~/.claude/settings.json)
///     or of the Antigravity CLI (~/.gemini/antigravity-cli/settings.json), with a backup of the file
///     (<see cref="StatusLineFile" />).
/// </summary>
internal static class SettingsCommands
{
    public static int Install(string[] args, ILogger logger)
    {
        return Edit(args, logger, true);
    }

    public static int Uninstall(string[] args, ILogger logger)
    {
        return Edit(args, logger, false);
    }

    /// <summary>
    ///     --command-path names the CLI the way the status line should reach it: the Linux installer
    ///     passes the stable "current" symlink, while the process itself only knows the resolved folder.
    /// </summary>
    private static int Edit(string[] args, ILogger logger, bool install)
    {
        if (!TryParse(args, out var agent, out var exe))
        {
            Console.Error.WriteLine("Expected [--agent claude|antigravity] [--command-path <full path>].");
            return 2;
        }

        if (exe is null)
        {
            Console.Error.WriteLine("Cannot tell where this executable lives.");
            return 1;
        }

        var file = StatusLineFile.For(agent, exe);
        try
        {
            return install ? Install(file, logger) : Uninstall(file, logger);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            logger.LogError(error, "settings: could not update {Settings}", file.SettingsPath);
            Console.Error.WriteLine($"Could not update {file.SettingsPath}: {error.Message}");
            return 1;
        }
    }

    private static bool TryParse(string[] args, out AgentKind agent, out string? exe)
    {
        agent = AgentKind.Claude;
        exe = Environment.ProcessPath;
        for (var i = 0; i < args.Length; i++)
        {
            var value = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--agent" when AgentKinds.Parse(value) is AgentKind.Claude or AgentKind.Antigravity:
                    agent = AgentKinds.Parse(value)!.Value;
                    i++;
                    break;
                case "--command-path" when value is not null && Path.IsPathFullyQualified(value):
                    exe = value;
                    i++;
                    break;
                default:
                    return false;
            }
        }

        return true;
    }

    private static int Install(StatusLineFile file, ILogger logger)
    {
        switch (file.Install())
        {
            case StatusLineOutcome.AlreadySet:
                Console.WriteLine($"Status line already set in {file.SettingsPath}");
                return 0;
            case StatusLineOutcome.Conflict:
                Console.Error.WriteLine($"{file.SettingsPath} already has another statusLine; left it unchanged.");
                return 3;
            default:
                logger.LogInformation("settings: status line set to '{Command}' in {Settings}", file.Command,
                    file.SettingsPath);
                Console.WriteLine($"Status line added to {file.SettingsPath}: {file.Command}");
                return 0;
        }
    }

    private static int Uninstall(StatusLineFile file, ILogger logger)
    {
        switch (file.Uninstall())
        {
            case StatusLineRemoval.NoFile:
                Console.WriteLine("No settings file; nothing to remove.");
                return 0;
            case StatusLineRemoval.NotOurs:
                Console.WriteLine("The status line is not this helper's; nothing removed.");
                return 0;
            default:
                logger.LogInformation("settings: status line removed from {Settings}", file.SettingsPath);
                Console.WriteLine($"Status line removed from {file.SettingsPath}");
                return 0;
        }
    }
}