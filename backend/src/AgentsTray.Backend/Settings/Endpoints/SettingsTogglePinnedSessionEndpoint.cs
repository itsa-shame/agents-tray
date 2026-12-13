using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Settings.Endpoints;

/// <summary><c>settings.togglePinnedSession</c>: <see cref="ISettingsApi" />'s TogglePinnedSessionAsync.</summary>
internal sealed class SettingsTogglePinnedSessionEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsTogglePinnedSession;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.TogglePinnedSessionAsync(parameters.Get<RecentSession>("session"));
    }
}
