using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.MachineHost.Remote;

internal sealed class RemoteMachineCommands(RpcConnection machine) : IMachineCommands
{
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
