using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Protocol.Models;

namespace AgentsTray.Protocol;

/// <summary>
///     The settings and subscriptions as the backend last published them, read without a call. A change is saved first,
///     then published: <see cref="Changed" /> fires after both values are the new ones, and before the call that made the
///     change completes.
/// </summary>
public interface IBackendState
{
    AppConfig Config { get; }

    AccountsState Accounts { get; }

    BackendInfo Info { get; }

    event EventHandler? Changed;
}
