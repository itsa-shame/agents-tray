using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.MachineHost.Rpc.Endpoints;

/// <summary><c>machine.commands.signIn</c>: <see cref="IMachineCommands" />'s SignInAsync.</summary>
internal sealed class MachineCommandsSignInEndpoint(IMachineCommands commands) : RpcEndpoint<LaunchCommand>
{
    public override string Method => MachineProtocol.CommandsSignIn;

    protected override Task<LaunchCommand> ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return commands.SignInAsync(parameters.Get<AgentKind>("agent"), parameters.Get<string>("accountId"));
    }
}
