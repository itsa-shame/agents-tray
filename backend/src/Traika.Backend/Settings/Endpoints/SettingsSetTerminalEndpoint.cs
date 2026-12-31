using Traika.Domain.Config;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.setTerminal</c>: <see cref="ISettingsApi" />'s SetTerminalAsync.</summary>
internal sealed class SettingsSetTerminalEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetTerminal;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetTerminalAsync(parameters.Get<TerminalTarget>("terminal"));
    }
}
