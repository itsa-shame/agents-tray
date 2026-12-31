using Traika.Domain.Config;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Settings.Endpoints;

/// <summary><c>settings.setLanguage</c>: <see cref="ISettingsApi" />'s SetLanguageAsync.</summary>
internal sealed class SettingsSetLanguageEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetLanguage;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetLanguageAsync(parameters.Get<Language>("language"));
    }
}
