using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.togglePinnedSession</c>: <see cref="ISettingsApi" />'s TogglePinnedSessionAsync.</summary>
internal sealed class SettingsTogglePinnedSessionEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsTogglePinnedSession;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.TogglePinnedSessionAsync(parameters.Get<RecentSession>("session"));
    }
}
