using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

/// <summary>
///     A machine at the other end of a channel (<see cref="MachineProtocol" />; <see cref="Rpc.MachineEndpoints" /> answers
///     there): hello said, its published state mirrored from the welcome and <c>machine.state.changed</c>, each part a
///     call. It does not connect again: when the channel ends (<see cref="Completion" />) its calls fail as
///     <see cref="BackendErrorCode.Unavailable" />, and whoever made it makes another. Which protocol and build the
///     machine has is told, not judged: the caller decides whether to keep it.
/// </summary>
public sealed class RemoteMachineHost : IMachineHost, IAsyncDisposable
{
    public IMachineState State => _state;

    public IMachineScans Scans { get; }

    public IMachineSessions Sessions { get; }

    public IMachineSubscriptions Subscriptions { get; }

    public IMachineInstallations Installations { get; }

    public IMachineSettings Settings { get; }

    public IMachineCommands Commands { get; }

    public IMachineCopies Copies { get; }

    public IMachineMemory Memory { get; }

    public IMachineToolkit Toolkit { get; }

    public IMachineLaunches Launches { get; }

    /// <summary>The machine protocol the other end speaks.</summary>
    public int Protocol { get; }

    /// <summary>The build of the other end.</summary>
    public string Build { get; }

    /// <summary>Ends when the channel ends (the machine's part went, the channel closed, or this was disposed).</summary>
    public Task Completion => _connection.Completion;

    private readonly RpcConnection _connection;
    private readonly RemoteMachineState _state;

    private RemoteMachineHost(RpcConnection connection, RemoteMachineState state, RemoteMachineLaunches launches,
        MachineWelcome welcome)
    {
        _connection = connection;
        _state = state;
        Protocol = welcome.Protocol;
        Build = welcome.Build;
        Scans = new RemoteMachineScans(connection);
        Sessions = new RemoteMachineSessions(connection);
        Subscriptions = new RemoteMachineSubscriptions(connection);
        Installations = new RemoteMachineInstallations(connection);
        Settings = new RemoteMachineSettings(connection);
        Commands = new RemoteMachineCommands(connection);
        Copies = new RemoteMachineCopies(connection);
        Memory = new RemoteMachineMemory(connection);
        Toolkit = new RemoteMachineToolkit(connection);
        Launches = launches;
    }

    public ValueTask DisposeAsync()
    {
        return _connection.DisposeAsync();
    }

    /// <summary>Says hello over <paramref name="channel" />, which this host owns from now on.</summary>
    /// <exception cref="BackendException">The hello failed: the other end went, or does not speak the machine protocol.</exception>
    public static async Task<RemoteMachineHost> ConnectAsync(Stream channel, CancellationToken cancel = default)
    {
        var state = new RemoteMachineState();
        RemoteMachineLaunches? launches = null;
        var connection = new RpcConnection(channel, new RpcHandlers
        {
            Notification = (method, parameters) =>
            {
                if (method == MachineProtocol.StateChanged) state.Published(parameters.As<MachineState>());
                else if (method == MachineProtocol.PromptNotTyped) launches?.Told(parameters.As<UntypedPrompt>());
            }
        });
        launches = new RemoteMachineLaunches(connection);
        connection.Start();
        try
        {
            var welcome = await connection.CallAsync<MachineWelcome>(MachineProtocol.Hello,
                new MachineHello(MachineProtocol.Version, BackendBuild.Current), cancel).ConfigureAwait(false);
            state.Welcomed(welcome.State);
            return new RemoteMachineHost(connection, state, launches, welcome);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
