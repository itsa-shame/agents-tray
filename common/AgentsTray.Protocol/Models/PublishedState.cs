using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;

namespace AgentsTray.Protocol.Models;

/// <summary>
///     The settings and subscriptions as the backend publishes them (<c>state.changed</c>, the welcome): the
///     subscriptions without their protected tokens, which only the backend and the CLI read.
/// </summary>
public sealed record PublishedState(AppConfig Config, AccountsState Accounts)
{
    public static PublishedState Of(AppConfig config, AccountsState accounts)
    {
        return new PublishedState(config,
            accounts with { Accounts = accounts.Accounts.Select(account => account with { ProtectedToken = null }).ToList() });
    }
}
