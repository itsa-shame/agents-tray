using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Repositories;

namespace AgentsToolkit.Persistence.Mapping;

/// <summary>
///     A launch's settings (<see cref="LaunchSettings" />) read where they are kept: the agent's version row, the
///     subscription's row, and the agent's configurations only when one was asked for. What the running app answers
///     from memory (<see cref="LaunchSettings.From" />) is the same for the same saved state; a test holds them together.
/// </summary>
public static class LaunchSettingsMapper
{
    public static LaunchSettings Read(IUnitOfWork work, LaunchQuery query)
    {
        return new LaunchSettings(
            work.AgentVersions.FindById(query.Agent)?.Pref ?? AgentVersionPref.None,
            work.Accounts.FindById(query.AccountId),
            query.ConfigId is null
                ? null
                : AppConfigMapper.ReadLaunchConfigs(work, LaunchPresets.All).For(query.Agent).Items)
        {
            Telemetry = AppConfigMapper.ReadTelemetry(work),
            Browser = SubscriptionKeys.IsKey(query.AccountId)
                ? work.BrowserProfiles.FindById(query.AccountId)?.Profile
                : null
        };
    }
}
