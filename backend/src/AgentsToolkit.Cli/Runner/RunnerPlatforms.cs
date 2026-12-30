using AgentsToolkit.Cli.Runner.Typing;
using AgentsToolkit.Cli.Runner.Unix;
using AgentsToolkit.Cli.Runner.Windows;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Runner;

internal static class RunnerPlatforms
{
    /// <summary>How long ps may take for the Unix runner.</summary>
    private static readonly TimeSpan PsTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     The runner's part on this system, made before the agent starts (Windows: the runner in its job object); one that
    ///     only attaches when that cannot be set up.
    /// </summary>
    /// <param name="console">The session's own pseudo terminal, when it has one (macOS, Linux): the runner can type there.</param>
    internal static IRunnerPlatform Prepare(HostOs os, ILogger logger, IRunnerConsole? console = null)
    {
        IRunnerPlatform? platform = os == HostOs.Windows
            ? OperatingSystem.IsWindows() ? WindowsRunnerPlatform.TryCreate(logger) : null
            : UnixRunnerPlatform.TryCreate(new ProcessCommandRunner(PsTimeout), logger);
        platform ??= new PortableRunnerPlatform();
        return console is null ? platform : new TypingRunnerPlatform(platform, console);
    }
}
