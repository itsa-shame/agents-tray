using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Client;

/// <summary>
///     The backend's state as last published (the welcome, then every <c>state.changed</c>). Changed fires on the
///     connection's reading thread, before the call that made the change completes.
/// </summary>
public sealed class RemoteState : IBackendState
{
    public AppConfig Config => _state.Config;

    public AccountsState Accounts => _state.Accounts;

    public IReadOnlyList<ServerSettings> Servers => _state.Servers;

    public BackendInfo Info { get; private set; }

    private PublishedState _state;

    internal RemoteState(BackendWelcome welcome)
    {
        Info = welcome.Info;
        _state = welcome.State;
    }

    public event EventHandler? Changed;

    internal void Publish(PublishedState state, BackendInfo? info = null)
    {
        _state = state;
        if (info is not null) Info = info;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
