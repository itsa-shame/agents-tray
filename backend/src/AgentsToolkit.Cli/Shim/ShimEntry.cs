using AgentsToolkit.Core.Services.FolderSync.Mutagen;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Cli.Shim;

/// <summary>
///     The shim's start: the system's ssh and the tray's SSH configuration from the variables the backend gives Mutagen's
///     daemon and the exchange's git (<see cref="MutagenVariables" />). It keeps no log of its own (stdout is the caller's
///     channel, and its variables need not name the data folder): what fails is said on stderr, which Mutagen logs in the
///     backend's log and git in its error.
/// </summary>
internal static class ShimEntry
{
    private const int Failed = 255;

    public static int Run(ShimMode mode, string[] args)
    {
        var ssh = Environment.GetEnvironmentVariable(MutagenVariables.RealSsh);
        var config = Environment.GetEnvironmentVariable(MutagenVariables.SshConfig);
        if (string.IsNullOrEmpty(ssh) || string.IsNullOrEmpty(config))
        {
            using var stderr = Console.OpenStandardError();
            stderr.Write(System.Text.Encoding.UTF8.GetBytes(
                $"agents-toolkit-cli ({mode}): {MutagenVariables.RealSsh} and {MutagenVariables.SshConfig} must be set\n"));
            return Failed;
        }

        return new WindowsSshShim(mode, ssh, config, NullLogger.Instance).Run(args);
    }
}
