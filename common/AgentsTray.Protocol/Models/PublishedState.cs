using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;

namespace AgentsTray.Protocol.Models;

/// <summary>
///     The settings and subscriptions as the backend publishes them (<c>state.changed</c>, the welcome): this computer's
///     settings, the subscriptions of this computer and of every server whose subscriptions the backend has (each stamped
///     with its machine) without their protected tokens, which only the backends and the CLI read, and each such server's
///     own settings.
/// </summary>
public sealed record PublishedState(AppConfig Config, AccountsState Accounts)
{
    public IReadOnlyList<ServerSettings> Servers { get; init; } = [];

    public static PublishedState Of(AppConfig config, AccountsState accounts, IReadOnlyList<ServerSettings>? servers = null)
    {
        return new PublishedState(config,
            accounts with { Accounts = accounts.Accounts.Select(account => account with { ProtectedToken = null }).ToList() })
        {
            Servers = servers ?? []
        };
    }
}
