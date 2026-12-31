using System.Text.Json;
using Traika.Core.Instance.Protocol;
using Traika.Core.Services.Settings.State;
using Traika.Domain.Agents;
using Traika.Domain.Launch;
using Traika.MachineHost.State;
using Traika.Protocol;
using Traika.Protocol.Rpc;

namespace Traika.Backend.Launch.Endpoints;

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
