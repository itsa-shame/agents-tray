using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.apply</c>: <see cref="ISettingsApi" />'s ApplyAsync.</summary>
internal sealed class SettingsApplyEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsApply;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.ApplyAsync(parameters.Get<SettingsDraft>("draft"));
    }
}
