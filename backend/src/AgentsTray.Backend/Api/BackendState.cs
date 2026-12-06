using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;

namespace AgentsTray.Backend.Api;

/// <summary>The state in use as the API publishes it: AppState saves first, then changes and fires Changed.</summary>
public sealed class BackendState : IBackendState
{
    public AppConfig Config => _state.Config;

    public AccountsState Accounts => _state.Accounts;

    public BackendInfo Info { get; }

    private readonly AppState _state;

    public BackendState(AppState state, bool savesChanges)
    {
        _state = state;
        Info = new BackendInfo(state.Paths.DataDir, savesChanges);
        _state.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Changed;
}
