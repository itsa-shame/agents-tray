using AgentsTray.Domain.Config.Draft;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Settings.Endpoints;

/// <summary><c>settings.apply</c>: <see cref="ISettingsApi" />'s ApplyAsync.</summary>
internal sealed class SettingsApplyEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsApply;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.ApplyAsync(parameters.Get<SettingsDraft>("draft"));
    }
}
