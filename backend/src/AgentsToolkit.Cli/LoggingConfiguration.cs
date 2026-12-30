using System.Globalization;
using AgentsToolkit.Core.Logging;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;
using Serilog.Sinks.SystemConsole.Themes;

namespace AgentsToolkit.Cli;

/// <summary>
///     The CLI's loggers. Every line goes to the shared cli-yyyyMMdd.log (<see cref="AppLogging" />), so the file holds what
///     the terminal showed plus the stack traces. Unless the command must stay silent, every line also goes to the terminal
///     as plain text: warnings and errors on stderr, the rest on stdout, without the file's timestamps and levels.
/// </summary>
internal static class LoggingConfiguration
{
    private const string TerminalTemplate = "{Message:l}{NewLine}";

    /// <param name="toTerminal">False for the status line: the agents show its output as the status line itself.</param>
    public static ILoggerFactory Create(string logDir, bool toTerminal)
    {
        var configuration = AppLogging.Configure(logDir, "cli");
        if (toTerminal)
        {
            configuration.WriteTo.Console(
                outputTemplate: TerminalTemplate,
                formatProvider: CultureInfo.InvariantCulture,
                standardErrorFromLevel: LogEventLevel.Warning,
                theme: ConsoleTheme.None);
        }

        return new SerilogLoggerFactory(configuration.CreateLogger(), true);
    }
}
