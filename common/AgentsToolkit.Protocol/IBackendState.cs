using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Protocol;

/// <summary>
///     The settings and subscriptions as the backend last published them, read without a call. A change is saved first,
///     then published: <see cref="Changed" /> fires after both values are the new ones, and before the call that made the
///     change completes.
/// </summary>
public interface IBackendState
{
    /// <summary>This computer's settings.</summary>
    AppConfig Config { get; }

    /// <summary>This computer's subscriptions, then every server's the backend has, each stamped with its machine.</summary>
    AccountsState Accounts { get; }

    /// <summary>The own settings of each server whose subscriptions are listed.</summary>
    IReadOnlyList<ServerSettings> Servers { get; }

    BackendInfo Info { get; }

    event EventHandler? Changed;
}
