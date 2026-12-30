using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost.Errors;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>What this machine's terminals would run, from Core's commands; finding the tools reads folders: off the caller's thread.</summary>
public sealed class LocalMachineCommands(MachineCommands commands) : IMachineCommands
{
    public Task<LaunchCommand> SignInAsync(AgentKind agent, string accountId)
    {
        return BackendErrors.OffThread(() => commands.SignIn(agent, accountId));
    }

    public Task<LaunchCommand> InstallAsync(AgentKind agent, InstallMethod method)
    {
        return BackendErrors.OffThread(() => commands.Install(agent, method));
    }

    public Task<LaunchCommand> SwitchAsync(AgentInstall install, string version)
    {
        return BackendErrors.OffThread(() => commands.Switch(install, version));
    }

    public Task<LaunchCommand> UninstallAsync(AgentInstall install)
    {
        return BackendErrors.OffThread(() => commands.Uninstall(install));
    }
}
