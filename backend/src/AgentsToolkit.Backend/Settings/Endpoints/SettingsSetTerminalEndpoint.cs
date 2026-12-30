using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.setTerminal</c>: <see cref="ISettingsApi" />'s SetTerminalAsync.</summary>
internal sealed class SettingsSetTerminalEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetTerminal;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetTerminalAsync(parameters.Get<TerminalTarget>("terminal"));
    }
}
