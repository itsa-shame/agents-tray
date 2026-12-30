using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Installations.Freeze;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Installations.Helpers;

/// <summary>
///     What a launch from the tray takes from the versions page: the chosen install, and the Antigravity CLI's
///     freeze.
/// </summary>
public static class LaunchChoice
{
    /// <summary>The install chosen on the versions page while its file exists, else the agent's own search.</summary>
    /// <param name="pref">The agent's choices on the versions page; null when it has none.</param>
    public static string? Executable(IAgent agent, AgentVersionPref? pref)
    {
        return pref?.Install is { } chosen && File.Exists(chosen) ? chosen : agent.FindExecutable();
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