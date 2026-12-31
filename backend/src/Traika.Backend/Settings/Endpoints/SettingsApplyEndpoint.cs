using Traika.Domain.Config.Draft;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.apply</c>: <see cref="ISettingsApi" />'s ApplyAsync.</summary>
internal sealed class SettingsApplyEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsApply;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.ApplyAsync(parameters.Get<SettingsDraft>("draft"));
    }
}
