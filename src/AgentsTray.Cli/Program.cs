using AgentsTray.Cli;
using AgentsTray.Cli.Commands;
using AgentsTray.Core.IO;
using AgentsTray.Core.Paths;
using Microsoft.Extensions.Logging;

var paths = AppPaths.Default();

// Commands that only print lines skip .NET's terminal setup and its escape sequences (PlainConsole); run, switch and
// install stay interactive (Ctrl+C, Enter at the end).
if (args is not ["run", ..] and not ["switch", ..] and not ["install", ..] and not
    ["uninstall", ..]) PlainConsole.Use();

// The status line writes only to the file: the agents show the command's output as the status line itself.
var statusLine = args is ["statusline"] or ["statusline", "--agent", "claude" or "antigravity"];
using var loggers = LoggingConfiguration.Create(paths.LogDir, !statusLine);

return args switch
{
    ["statusline"] or ["statusline", "--agent", "claude"] => StatusLineCommand.Run(Console.OpenStandardInput(), paths,
        loggers.CreateLogger(typeof(StatusLineCommand))),
    ["statusline", "--agent", "antigravity"] => StatusLineCommand.RunAntigravity(Console.OpenStandardInput(), paths,
        loggers.CreateLogger(typeof(StatusLineCommand))),
    ["run", .. var rest] => RunCommand.Run(rest, paths, loggers.CreateLogger(typeof(RunCommand))),
    ["switch", .. var rest] => await SwitchCommand.RunAsync(rest, paths, loggers.CreateLogger(typeof(SwitchCommand))),
    ["install", .. var rest] => InstallCommand.Run(rest, paths, loggers.CreateLogger(typeof(InstallCommand))),
    ["uninstall", .. var rest] => UninstallCommand.Run(rest, paths, loggers.CreateLogger(typeof(UninstallCommand))),
    ["versions"] => VersionsCommand.Run(paths, loggers.CreateLogger(typeof(VersionsCommand))),
    ["install-statusline", .. var rest] => SettingsCommands.Install(rest,
        loggers.CreateLogger(typeof(SettingsCommands))),
    ["uninstall-statusline", .. var rest] => SettingsCommands.Uninstall(rest,
        loggers.CreateLogger(typeof(SettingsCommands))),
    _ => Usage(loggers.CreateLogger(typeof(Program)))
};

static int Usage(ILogger logger)
{
    logger.LogWarning("{Usage}", """
                            agents-tray-cli: helper of the Agents tray app.

                              statusline [--agent antigravity]   status-line command of Claude Code (default) or the Antigravity
                                                                 CLI: saves context, state and rate limits
                              run [--cwd <folder>] [--agent claude|codex|antigravity] [--account <id>] [--resume <id>] [--sign-in]
                                  [--config <id>]                start the agent in the folder (default: current); --account
                                                                 picks the subscription (default: the main one); --sign-in
                                                                 runs codex login instead (Codex only); --config adds the flags
                                                                 and variables of a launch configuration (config.json)
                              switch --agent claude|codex|antigravity --install <path> --to <version>
                                                                 move that install of the agent to the version with its
                                                                 install method's own command (shown before it runs); waits
                                                                 for Enter at the end
                              install --agent claude|codex|antigravity --method native|standalone|script|npm|homebrew|winget
                                                                 install the agent with one of its documented methods (the
                                                                 command is shown before it runs); waits for Enter at the end
                              uninstall --agent claude|codex|antigravity --install <path>
                                                                 remove that install: its package manager's command, or the
                                                                 files of the agent's own installer (settings and sign-ins
                                                                 stay); waits for Enter at the end
                              versions                          list every install of every agent found on this machine,
                                                                 the one the tray runs and whether updates are frozen
                              install-statusline [--agent antigravity] [--command-path <path>]
                                                                 add the status-line command to Claude Code's settings.json
                                                                 (or the Antigravity CLI's; path: how to reach this CLI,
                                                                 default: where it runs from)
                              uninstall-statusline [--agent antigravity] [--command-path <path>]
                                                                 remove it again
                            """);
    return 2;
}