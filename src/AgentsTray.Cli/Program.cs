using AgentsTray.Cli;
using AgentsTray.Core.IO;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;

var paths = AppPaths.Default();
var log = new FileLog(Path.Combine(paths.LogDir, "cli.log"));

// Commands that only print lines skip .NET's terminal setup and its escape sequences (PlainConsole); run and switch
// stay interactive (Ctrl+C, Enter at the end).
if (args is not ["run", ..] and not ["switch", ..])
{
    PlainConsole.Use();
}

return args switch
{
    ["statusline"] or ["statusline", "--agent", "claude"] => StatusLineCommand.Run(Console.OpenStandardInput(), paths, log),
    ["statusline", "--agent", "antigravity"] => StatusLineCommand.RunAntigravity(Console.OpenStandardInput(), paths, log),
    ["run", .. var rest] => RunCommand.Run(rest, paths, log),
    ["switch", .. var rest] => await SwitchCommand.RunAsync(rest, paths, log),
    ["versions"] => VersionsCommand.Run(paths),
    ["install-statusline", .. var rest] => SettingsCommands.Install(rest, log),
    ["uninstall-statusline", .. var rest] => SettingsCommands.Uninstall(rest, log),
    _ => Usage(),
};

static int Usage()
{
    Console.Error.WriteLine("""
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
          versions                           list every install of every agent found on this machine,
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
