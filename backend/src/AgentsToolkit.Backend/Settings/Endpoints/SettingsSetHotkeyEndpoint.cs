using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Settings.Endpoints;

/// <summary><c>settings.setHotkey</c>: <see cref="ISettingsApi" />'s SetHotkeyAsync.</summary>
internal sealed class SettingsSetHotkeyEndpoint(ISettingsApi settings) : RpcEndpoint
{
    public override string Method => BackendProtocol.SettingsSetHotkey;

    protected override Task ExecuteAsync(RpcParams parameters, CancellationToken cancel)
    {
        return settings.SetHotkeyAsync(parameters.Get<HotkeyAction>("action"), parameters.Optional<Hotkey>("hotkey"));
    }
}
