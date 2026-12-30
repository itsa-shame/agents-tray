using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Clients.Hub;

/// <summary>
///     The emulators' end of the harness hub (AGENTS_TOOLKIT_HUB, inherited from the app the test started): register, take
///     commands (long poll), report events, and record anything sent outward in the sink. Without a hub an emulator
///     runs on its own: it registers nowhere and gets no commands.
/// </summary>
public sealed class HubClient : IDisposable
{
    public bool Connected => _client is not null;

    public const string HubVariable = "AGENTS_TOOLKIT_HUB";

    private static readonly TimeSpan PollWait = TimeSpan.FromSeconds(20);
    private readonly HttpClient? _client;

    private HubClient(Uri? baseUri)
    {
        if (baseUri is null) return;

        _client = new HttpClient { BaseAddress = baseUri, Timeout = PollWait + TimeSpan.FromSeconds(10) };
    }

    public void Dispose()
    {
        _client?.Dispose();
    }

    public static HubClient FromEnvironment()
    {
        var value = Environment.GetEnvironmentVariable(HubVariable);
        return new HubClient(Uri.TryCreate(value, UriKind.Absolute, out var uri) ? uri : null);
    }

    /// <summary>Registers the agent; the answer carries its id and the commands queued for its kind.</summary>
    public async Task<Registration> RegisterAsync(JsonObject agent)
    {
        if (_client is null) return Registration.Offline;

        using var response = await _client.PostAsJsonAsync("control/agents", agent);
        response.EnsureSuccessStatusCode();
        var answer = await response.Content.ReadFromJsonAsync<JsonObject>() ?? [];
        return new Registration(answer["id"]?.GetValue<string>() ?? "", Commands(answer["commands"]));
    }

    /// <summary>The next commands for the agent, waiting up to 20 s for one; empty when none came.</summary>
    public async Task<IReadOnlyList<AgentCommand>> NextAsync(string id, CancellationToken cancellationToken)
    {
        if (_client is null) return [];

        using var response = await _client.GetAsync($"control/agents/{id}/commands", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent) return [];

        response.EnsureSuccessStatusCode();
        return Commands(await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken));
    }

    public async Task ReportAsync(string id, JsonObject agentEvent)
    {
        if (_client is null || id.Length == 0) return;

        using var response = await _client.PostAsJsonAsync($"control/agents/{id}/events", agentEvent);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Records something the program sent outward (a terminal request) in the hub's sink.</summary>
    public async Task SinkAsync(string kind, JsonObject record)
    {
        if (_client is null) return;

        using var response = await _client.PostAsJsonAsync($"sink/{kind}", record);
        response.EnsureSuccessStatusCode();
    }

    private static IReadOnlyList<AgentCommand> Commands(JsonNode? node)
    {
        return node is JsonArray array
            ? array.OfType<JsonObject>().Select(AgentCommand.From).ToList()
            : [];
    }
}
