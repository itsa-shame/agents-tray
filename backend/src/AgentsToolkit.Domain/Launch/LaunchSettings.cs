using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;

namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     The part of the settings one launch uses (<see cref="LaunchQuery" />): the running tray app answers it from the
///     state in use (<see cref="From" />, over <c>InstanceClient</c>), and without the app the CLI reads
///     it from the database (AgentsToolkit.Persistence: LaunchSettingsMapper). Compared by value.
/// </summary>
/// <param name="Pref">The agent's choices on the versions page: the install to run.</param>
/// <param name="Account">The subscription asked for; null when none has that id.</param>
/// <param name="Configs">The agent's launch configurations when one was asked for; else null.</param>
public sealed record LaunchSettings(AgentVersionPref Pref, Account? Account, IReadOnlyList<LaunchConfig>? Configs)
{
    /// <summary>The telemetry left on (the launch turns the agent's other switches off).</summary>
    public TelemetryChoices Telemetry { get; init; } = TelemetryChoices.None;

    /// <summary>The subscription's browser profile; a Claude agent starts with Claude in Chrome on when there is one.</summary>
    public BrowserProfile? Browser { get; init; }

    public bool Equals(LaunchSettings? other)
    {
        return other is not null && Pref == other.Pref && Account == other.Account && Telemetry == other.Telemetry &&
               Browser == other.Browser &&
               (Configs is null ? other.Configs is null : other.Configs is not null && Configs.SequenceEqual(other.Configs));
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Pref, Account, Configs?.Count);
    }

    /// <summary>The launch's settings in the state the app uses.</summary>
    public static LaunchSettings From(LaunchQuery query, AppConfig config, AccountsState accounts)
    {
        return new LaunchSettings(config.Versions.For(query.Agent), accounts.Find(query.AccountId),
            query.ConfigId is null ? null : config.LaunchConfigs.For(query.Agent).Items)
        {
            Telemetry = config.Telemetry,
            Browser = config.Browsers.For(query.AccountId)
        };
    }
}
