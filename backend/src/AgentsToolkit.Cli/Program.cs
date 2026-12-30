using AgentsToolkit.Cli;
using AgentsToolkit.Cli.Commands;
using AgentsToolkit.Cli.Shim;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents;
using Microsoft.Extensions.Logging;

// Windows: Mutagen and the folders' git run the CLI as their ssh and scp, from its mutagen-ssh folder.
if (WindowsSshShim.ModeOf(Environment.ProcessPath) is { } shim) return ShimEntry.Run(shim, args);

var paths = AppPaths.Default();
var agents = AgentsService.Default();
var askpass = new AskpassCommand(paths);
Command[] commands =
[
    new StatusLineCommand(paths, agents),
    new RunCommand(paths, agents),
    new SwitchCommand(paths, agents),
    new InstallCommand(paths, agents),
    new UninstallCommand(paths, agents),
    new VersionsCommand(paths, agents),
    new StatusLineSettingsCommand(true, paths, agents),
    new StatusLineSettingsCommand(false, paths, agents),
    new RelayCommand(paths),
    new AttachCommand(paths),
    new SshCommand(),
    new MemoryBridgeCommand(paths),
    new McpCommand(paths),
    new PtyChildCommand(),
    new SettingsExportCommand(paths),
    askpass
];

// ssh runs the CLI itself as its askpass helper, with the prompt as the only argument (docs/protocol/relay.md).
if (AskpassCommand.IsAsked(args, commands.Select(c => c.Name))) args = [askpass.Name, .. args];

var command = args is [var name, ..] ? commands.FirstOrDefault(c => c.Name == name) : null;

// The usage text is printed like any command's lines.
var window = command?.Window ?? CommandWindow.Lines;
if (window == CommandWindow.Lines) PlainConsole.Use();

// On a server the data folder is made 0700 before the log creates it.
if (command?.PrivateDataFolder == true && !MadePrivate(paths.DataDir)) return ExitCodes.Failed;

using var loggers = LoggingConfiguration.Create(paths.LogDir, window != CommandWindow.None);
return command is not null
    ? await command.RunAsync(args[1..], loggers.CreateLogger(command.GetType()))
    : PrintUsage(commands, args is ["--help"] or ["-h"] or ["help"], loggers.CreateLogger(typeof(Program)));

// Asked for (--help): on stdout, exit 0. An unknown command or none: on stderr, the usage exit code.
static int PrintUsage(IEnumerable<Command> commands, bool asked, ILogger logger)
{
    IEnumerable<string> lines =
    [
        "agents-toolkit-cli: helper of the Agents Toolkit app.",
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

// No log yet: it would go into the folder that could not be made private. stderr reaches ssh's caller.
static bool MadePrivate(string dataDir)
{
    try
    {
        PrivateFolder.Ensure(dataDir);
        return true;
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
    {
        using var stderr = Console.OpenStandardError();
        stderr.Write(System.Text.Encoding.UTF8.GetBytes($"agents-toolkit-cli: the data folder {dataDir}: {error.Message}\n"));
        return false;
    }
}
