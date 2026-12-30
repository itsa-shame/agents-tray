using AgentsToolkit.Core.Logging;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;

namespace AgentsToolkit.Cli.Runner;

/// <summary>
///     The runner's own log: the CLI's file only. Its lines come while the agent owns the terminal, where they would
///     break the agent's screen; the command's terminal log stays for what the user must see.
/// </summary>
internal static class RunnerLog
{
    public const string Category = "AgentsToolkit.Cli.Runner";

    public static ILoggerFactory Create(string logDir)
    {
        return new SerilogLoggerFactory(AppLogging.Create(logDir, "cli"), true);
    }
}
