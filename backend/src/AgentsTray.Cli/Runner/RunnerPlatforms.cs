using AgentsTray.Cli.Runner.Unix;
using AgentsTray.Cli.Runner.Windows;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Runner;

internal static class RunnerPlatforms
{
    /// <summary>How long ps may take for the Unix runner.</summary>
    private static readonly TimeSpan PsTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     The runner's part on this system, made before the agent starts (Windows: the runner in its job object); one that
    ///     only attaches when that cannot be set up.
    /// </summary>
    internal static IRunnerPlatform Prepare(HostOs os, ILogger logger)
    {
        IRunnerPlatform? platform = os == HostOs.Windows
            ? OperatingSystem.IsWindows() ? WindowsRunnerPlatform.TryCreate(logger) : null
            : UnixRunnerPlatform.TryCreate(new ProcessCommandRunner(PsTimeout), logger);
        return platform ?? new PortableRunnerPlatform();
    }
}
