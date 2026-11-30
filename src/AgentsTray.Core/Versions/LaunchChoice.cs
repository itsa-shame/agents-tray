using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Launch;

namespace AgentsTray.Core.Versions;

/// <summary>
///     What a launch from the tray takes from the versions page: the chosen install, and the Antigravity CLI's
///     freeze.
/// </summary>
public static class LaunchChoice
{
    /// <summary>The install chosen on the versions page while its file exists, else what the locator finds.</summary>
    public static string? Executable(AgentKind agent, AppConfig config, Func<AgentKind, string?> locate)
    {
        return config.Versions.For(agent).Install is { } chosen && File.Exists(chosen) ? chosen : locate(agent);
    }

    /// <summary>
    ///     The agent's process with the Antigravity CLI's updater off while its updates are frozen: the terminal the tray
    ///     opens inherits the tray's environment, which may predate the freeze written to the user's environment.
    /// </summary>
    public static ProcessStartSpec WithFreeze(ProcessStartSpec spec, AgentKind agent, IUserEnvironment userEnvironment)
    {
        if (agent != AgentKind.Antigravity ||
            !ClaudeUpdateSettings.IsTruthy(userEnvironment.Get(UpdateFreeze.AgyVariable))) return spec;

        var environment = new Dictionary<string, string?>(spec.Environment) { [UpdateFreeze.AgyVariable] = "true" };
        return spec with { Environment = environment };
    }
}