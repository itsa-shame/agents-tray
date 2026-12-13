using AgentsTray.Domain.Config;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Settings.Endpoints;

/// <summary><c>settings.setLanguage</c>: <see cref="ISettingsApi" />'s SetLanguageAsync.</summary>
internal sealed class SettingsSetLanguageEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetLanguage;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetLanguageAsync(parameters.Get<Language>("language"));
    }
}
