using Traika.Domain.Agents;
using Traika.Domain.Config;
using Traika.Domain.Config.Machines;
using Traika.Domain.Launch;

namespace Traika.Protocol;

/// <summary>What a published state says about one machine: this computer's settings, or a server's own.</summary>
public static class BackendStateViews
{
    /// <summary>The launch configurations a subscription of <paramref name="machineId" /> uses: this computer's, else the server's.</summary>
    public static AgentLaunchConfigs LaunchConfigsOf(this IBackendState state, string? machineId, AgentKind agent)
    {
        if (MachineIds.IsLocal(machineId)) return state.Config.LaunchConfigs.For(agent);

        return state.Servers.FirstOrDefault(server => server.MachineId == machineId)?.LaunchConfigs.For(agent)
               ?? AgentLaunchConfigs.None with { MachineId = machineId };
    }

    /// <summary>The version choices of <paramref name="machineId" />'s agents: this computer's, else the server's.</summary>
    public static AgentVersionPrefs VersionsOf(this IBackendState state, string? machineId)
    {
        if (MachineIds.IsLocal(machineId)) return state.Config.Versions;

        return state.Servers.FirstOrDefault(server => server.MachineId == machineId)?.Versions ?? AgentVersionPrefs.None;
    }
}
