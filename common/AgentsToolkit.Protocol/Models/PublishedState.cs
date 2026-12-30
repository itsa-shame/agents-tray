using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Protocol.Models;

/// <summary>
///     The settings and subscriptions as the backend publishes them (<c>state.changed</c>, the welcome): this computer's
///     settings, the subscriptions of this computer and of every server whose subscriptions the backend has (each stamped
///     with its machine), and each such server's own settings.
/// </summary>
public sealed record PublishedState(AppConfig Config, AccountsState Accounts)
{
    public IReadOnlyList<ServerSettings> Servers { get; init; } = [];

    public static PublishedState Of(AppConfig config, AccountsState accounts, IReadOnlyList<ServerSettings>? servers = null)
    {
        return new PublishedState(config, accounts)
        {
            Servers = servers ?? []
        };
    }
}
