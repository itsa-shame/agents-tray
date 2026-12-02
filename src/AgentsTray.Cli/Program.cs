using AgentsTray.Cli;
using AgentsTray.Cli.Commands;
using AgentsTray.Core.IO;
using AgentsTray.Core.Paths;
using Microsoft.Extensions.Logging;

var paths = AppPaths.Default();
Command[] commands =
[
    new StatusLineCommand(paths),
    new RunCommand(paths),
    new SwitchCommand(paths),
    new InstallCommand(paths),
    new UninstallCommand(paths),
    new VersionsCommand(paths),
    new StatusLineSettingsCommand(true),
    new StatusLineSettingsCommand(false)
];

var command = args is [var name, ..] ? commands.FirstOrDefault(c => c.Name == name) : null;

// The usage text is printed like any command's lines.
var window = command?.Window ?? CommandWindow.Lines;
if (window == CommandWindow.Lines) PlainConsole.Use();

using var loggers = LoggingConfiguration.Create(paths.LogDir, window != CommandWindow.None);
return command is not null
    ? await command.RunAsync(args[1..], loggers.CreateLogger(command.GetType()))
    : PrintUsage(commands, args is ["--help"] or ["-h"] or ["help"], loggers.CreateLogger(typeof(Program)));

// Asked for (--help): on stdout, exit 0. An unknown command or none: on stderr, the usage exit code.
static int PrintUsage(IEnumerable<Command> commands, bool asked, ILogger logger)
{
    IEnumerable<string> lines =
    [
        "agents-tray-cli: helper of the Agents tray app.",
        "",
        .. commands.SelectMany(c => c.Usage.ReplaceLineEndings("\n").Split('\n')).Select(line => "  " + line)
    ];
    var usage = string.Join(Environment.NewLine, lines);
    if (asked)
    {
        logger.LogInformation("{Usage}", usage);
        return ExitCodes.Ok;
    }

    logger.LogWarning("{Usage}", usage);
    return ExitCodes.Usage;
}
