using System.Text;
using AgentsTray.Cli.Relay;
using AgentsTray.Client;
using AgentsTray.Core.Paths;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Run on a server through ssh (docs/protocol/relay.md): connects to this user's backend, starting it in server mode
///     when none runs, and copies bytes both ways between stdin/stdout and the backend's channel until either side
///     closes. Its stdout carries the backend's protocol and nothing else; its own lines go to the log file, and a
///     failure also to stderr, which ssh shows the local side.
/// </summary>
internal sealed class RelayCommand(AppPaths paths) : Command
{
    public override string Name => "relay";

    public override string Usage =>
        """
        relay
            On a server, run through ssh by the tray: carries the backend's protocol between stdin/stdout and this
            user's backend, which it starts in server mode when none runs.
        """;

    public override CommandWindow Window => CommandWindow.None;

    public override bool PrivateDataFolder => true;

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var options = new BackendClientOptions(Path.Combine(paths.DataDir, BackendProtocol.InstanceFolder), Name,
            BackendExecutable.In(AppContext.BaseDirectory), [BackendProtocol.ServerSwitch]) { DetachStdio = true };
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

        logger.LogInformation("relay: connected to the backend on {Folder}", options.InstanceDir);
        RelayEnd end;
        await using (backend)
        {
            end = await ByteRelay.RunAsync(Console.OpenStandardInput(), Console.OpenStandardOutput(), backend,
                CancellationToken.None);
        }

        logger.LogInformation("relay: ended, {Side} closed first", end == RelayEnd.Input ? "its input" : "the backend");
        return ExitCodes.Ok;
    }

    /// <summary>A line on stderr, which ssh hands to the local side; stdout stays the protocol's.</summary>
    private static async Task TellAsync(string message)
    {
        await using var error = Console.OpenStandardError();
        await error.WriteAsync(Encoding.UTF8.GetBytes($"agents-tray-cli relay: {message}\n"));
    }
}
