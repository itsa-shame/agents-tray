using System.Text;
using AgentsToolkit.Cli.Relay;
using AgentsToolkit.Client;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     Run on a server through ssh (docs/protocol/relay.md): connects to this user's server part
///     (<c>agents-toolkit-server</c>), starting it when none runs, and copies bytes both ways between stdin/stdout and its
///     channel until either side closes. Its stdout carries the machine protocol and nothing else; its own lines go to
///     the log file, and a failure also to stderr, which ssh shows the local side.
/// </summary>
internal sealed class RelayCommand(AppPaths paths) : Command
{
    public override string Name => "relay";

    public override string Usage =>
        """
        relay
            On a server, run through ssh by the tray: carries the machine protocol between stdin/stdout and this
            user's server part (agents-toolkit-server), which it starts when none runs.
        """;

    public override CommandWindow Window => CommandWindow.None;

    public override bool PrivateDataFolder => true;

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var options = new BackendClientOptions(Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder), Name,
            ServerLayout.ServerIn(AppContext.BaseDirectory)) { DetachStdio = true };
        Stream backend;
        try
        {
            backend = await BackendChannel.OpenAsync(options, logger, CancellationToken.None);
        }
        catch (BackendException error)
        {
            await TellAsync(error.Message);
            throw new CommandFailure($"relay: {error.Message}", ExitCodes.Failed, error);
        }

        logger.LogInformation("relay: connected to the server part on {Folder}", options.InstanceDir);
        RelayEnd end;
        await using (backend)
        {
            end = await ByteRelay.RunAsync(Console.OpenStandardInput(), Console.OpenStandardOutput(), backend,
                CancellationToken.None);
        }

        logger.LogInformation("relay: ended, {Side} closed first", end == RelayEnd.Input ? "its input" : "the server part");
        return ExitCodes.Ok;
    }

    /// <summary>A line on stderr, which ssh hands to the local side; stdout stays the protocol's.</summary>
    private static async Task TellAsync(string message)
    {
        await using var error = Console.OpenStandardError();
        await error.WriteAsync(Encoding.UTF8.GetBytes($"agents-toolkit-cli relay: {message}\n"));
    }
}
