using System.Text.Json;
using AgentsTray.Core.Instance.Protocol;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.MachineHost.State;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Rpc;

namespace AgentsTray.Backend.Launch.Endpoints;

/// <summary>
///     <c>launch.settings</c>: what a launch of the CLI's <c>run</c> reads, from the state in use, in the CLI's own
///     wire form (<see cref="LaunchWire" />). JSON null when that state is not the saved one (a demo's): the CLI reads the
///     database itself then.
/// </summary>
internal sealed class LaunchSettingsEndpoint(AppState state, OpenedState opened) : IRpcEndpoint
{
    public string Method => BackendProtocol.LaunchSettings;

    public Task<JsonElement?> HandleAsync(RpcParams parameters, CancellationToken cancel)
    {
        var query = new LaunchQuery(parameters.Get<AgentKind>("agent"), parameters.Get<string>("account"),
            parameters.Optional<string>("config"));
        var settings = opened.Saved ? LaunchSettings.From(query, state.Config, state.Accounts) : null;
        using var answer = JsonDocument.Parse(LaunchWire.Encode(settings));
        return Task.FromResult<JsonElement?>(answer.RootElement.Clone());
    }
}
