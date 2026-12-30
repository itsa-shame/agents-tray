using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Cli.Mcp;

/// <summary>
///     <c>list_targets</c>: the subscriptions and launch configurations a session can be opened with. Of a
///     configuration's variables only the names are told: a value may be a key.
/// </summary>
internal sealed class ListTargetsTool(ITray tray) : IMcpTool
{
    private static readonly JsonSerializerOptions Readable = new()
        { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public string Name => "list_targets";

    public string Description =>
        "Lists the subscriptions and launch configurations of Claude Code, Codex and Antigravity that open_session and run_headless can use, with the default of each agent. A subscription with a \"server\" runs on that server, in the server's copy of the folder: use one only when the user asks for it. Call this when the user names a subscription, a server or a configuration, or when the defaults do not fit.";

    public JsonObject InputSchema => new() { ["type"] = "object", ["properties"] = new JsonObject() };

    public bool ReadOnly => true;

    public async Task<string> CallAsync(RpcParams arguments, CancellationToken cancel)
    {
        await using var backend = await tray.OpenAsync(cancel).ConfigureAwait(false);
        var targets = backend.Targets;
        return new JsonObject
        {
            ["agents"] = new JsonArray([.. AgentKinds.All.Select(agent => Agent(targets, agent))])
        }.ToJsonString(Readable);
    }

    private static JsonObject Agent(Targets targets, AgentKind agent)
    {
        return new JsonObject
        {
            ["agent"] = AgentKinds.Code(agent),
            ["default_subscription"] = targets.DefaultOf(agent).Key,
            ["subscriptions"] = new JsonArray([
                .. targets.SubscriptionsOf(agent).Select(account => Subscription(targets, account))
            ]),
            ["configurations"] = new JsonArray([
                .. targets.SubscriptionsOf(agent).Select(account => account.MachineId).Distinct()
                    .SelectMany(machine => targets.ConfigsOf(machine).For(agent).Items
                        .Select(config => Configuration(targets, machine, config)))
            ])
        };
    }

    private static JsonObject Subscription(Targets targets, Account account)
    {
        return OnServer(targets, account.MachineId, new JsonObject
        {
            ["id"] = account.Key,
            ["name"] = account.Name,
            ["configuration"] = targets.ConfigsOf(account.MachineId).For(account.Agent).ForSubscription(account.Id)?.Id
        });
    }

    /// <summary>A server's entry names the server; this computer's has no such line.</summary>
    private static JsonObject OnServer(Targets targets, string? machine, JsonObject entry)
    {
        if (machine is not null) entry["server"] = targets.ServerName(machine);
        return entry;
    }

    private static JsonObject Configuration(Targets targets, string? machine, LaunchConfig config)
    {
        return OnServer(targets, machine, new JsonObject
        {
            ["id"] = config.Id,
            ["name"] = config.Name,
            ["arguments"] = string.Join(' ',
                config.Arguments.Select(argument => argument.HasValue ? $"{argument.Flag} {argument.Value}" : argument.Flag)),
            ["variables"] = new JsonArray([.. config.Environment.Select(variable => JsonValue.Create(variable.Name))])
        });
    }
}
