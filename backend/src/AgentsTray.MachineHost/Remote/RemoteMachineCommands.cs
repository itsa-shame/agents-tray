using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Remote;

internal sealed class RemoteMachineCommands(RpcConnection machine) : IMachineCommands
{
    public Task<LaunchCommand> SetupTokenAsync()
    {
        return machine.CallAsync<LaunchCommand>(MachineProtocol.CommandsSetupToken, RpcArgs.Empty);
    }

    public Task<LaunchCommand> SignInAsync(AgentKind agent, string accountId)
    {
        return machine.CallAsync<LaunchCommand>(MachineProtocol.CommandsSignIn,
            RpcArgs.Of("agent", agent, "accountId", accountId));
    }

    public Task<LaunchCommand> InstallAsync(AgentKind agent, InstallMethod method)
    {
        return machine.CallAsync<LaunchCommand>(MachineProtocol.CommandsInstall,
            RpcArgs.Of("agent", agent, "method", method));
    }

    public Task<LaunchCommand> SwitchAsync(AgentInstall install, string version)
    {
        return machine.CallAsync<LaunchCommand>(MachineProtocol.CommandsSwitch,
            RpcArgs.Of("install", install, "version", version));
    }

    public Task<LaunchCommand> UninstallAsync(AgentInstall install)
    {
        return machine.CallAsync<LaunchCommand>(MachineProtocol.CommandsUninstall, RpcArgs.Of("install", install));
    }
}
