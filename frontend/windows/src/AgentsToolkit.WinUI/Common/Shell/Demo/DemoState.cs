using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.WinUI.Common.Shell.Demo;

/// <summary>The demo backend's state with made-up servers' subscriptions laid over it (<c>--screenshots</c> only).</summary>
public sealed class DemoState(IBackendState inner, Func<AccountsState, AccountsState> accounts) : IBackendState
{
    public AppConfig Config => inner.Config;

    public AccountsState Accounts => accounts(inner.Accounts);

    public IReadOnlyList<ServerSettings> Servers => inner.Servers;

    public BackendInfo Info => inner.Info;

    public event EventHandler? Changed
    {
        add => inner.Changed += value;
        remove => inner.Changed -= value;
    }
}
