using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.StatusLine;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     install-statusline and uninstall-statusline: add or remove this helper as the status-line command of Claude Code
///     (~/.claude/settings.json) or of the Antigravity CLI (~/.gemini/antigravity-cli/settings.json), with a backup of
///     the file (<see cref="StatusLineFile" />).
/// </summary>
/// <param name="install">True for install-statusline, false for uninstall-statusline.</param>
internal sealed class StatusLineSettingsCommand(bool install, AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => install ? "install-statusline" : "uninstall-statusline";

    public override string Usage => install
        ? """
          install-statusline [--agent claude|antigravity] [--command-path <path>]
              Adds the status-line command to the settings.json of Claude Code (default) or of the Antigravity CLI;
              --command-path: how the status line reaches this CLI (default: where it runs from).
          """
        : """
          uninstall-statusline [--agent claude|antigravity] [--command-path <path>]
              Removes it again.
          """;

    public override CommandWindow Window => CommandWindow.Lines;

    protected override IReadOnlyCollection<string> Options => ["--agent", "--command-path"];

    /// <summary>
    ///     --command-path names the CLI the way the status line should reach it: the Linux installer
    ///     passes the stable "current" symlink, while the process itself only knows the resolved folder.
    /// </summary>
    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var statusLines = new StatusLineService(agents, paths);
        var agent = arguments.Agent(AgentKind.Claude, statusLines.Agents);
        var exe = arguments.Optional("--command-path", Path.IsPathFullyQualified, "a full path")
                  ?? Environment.ProcessPath
                  ?? throw new CommandFailure("Cannot tell where this executable lives.");
        var file = statusLines.FileOf(agent, new TrayCli(Host.Current, exe));
        try
        {
            return Task.FromResult(install ? Add(file, logger) : Remove(file, logger));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            throw new CommandFailure($"Could not update {file.SettingsPath}: {error.Message}", cause: error);
        }
    }

    private static int Add(StatusLineFile file, ILogger logger)
    {
        switch (file.Install())
        {
            case StatusLineOutcome.AlreadySet:
                logger.LogInformation("Status line already set in {Settings}", file.SettingsPath);
                return ExitCodes.Ok;
            case StatusLineOutcome.Conflict:
                logger.LogWarning("{Settings} already has another statusLine; left it unchanged.", file.SettingsPath);
                return ExitCodes.Conflict;
            default:
                logger.LogInformation("Status line added to {Settings}: {Command}", file.SettingsPath, file.Command);
                return ExitCodes.Ok;
        }
    }

    private static int Remove(StatusLineFile file, ILogger logger)
    {
        switch (file.Uninstall())
        {
            case StatusLineRemoval.NoFile:
                logger.LogInformation("No settings file; nothing to remove.");
                break;
            case StatusLineRemoval.NotOurs:
                logger.LogInformation("The status line is not this helper's; nothing removed.");
                break;
            default:
                logger.LogInformation("Status line removed from {Settings}", file.SettingsPath);
                break;
        }

        return ExitCodes.Ok;
    }
}
