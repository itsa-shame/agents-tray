using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.MachineHost.Errors;

namespace AgentsTray.MachineHost.Local;

/// <summary>What this machine's terminals would run, from Core's commands; finding the tools reads folders: off the caller's thread.</summary>
public sealed class LocalMachineCommands(MachineCommands commands) : IMachineCommands
{
    public Task<LaunchCommand> SetupTokenAsync()
    {
        return BackendErrors.OffThread(commands.SetupToken);
    }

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
