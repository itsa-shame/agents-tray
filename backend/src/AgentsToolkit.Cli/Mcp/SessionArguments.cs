using System.Text.Json.Nodes;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Cli.Mcp;

/// <summary>The arguments <c>open_session</c> and <c>run_headless</c> share: who works, where, on what.</summary>
internal sealed record SessionArguments(AgentKind Agent, string Folder, string Prompt, string? Subscription, string? Configuration)
{
    /// <summary>Their JSON schema; the prompt is described by the tool.</summary>
    public static JsonObject Schema(string prompt)
    {
        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject
            {
                ["agent"] = new JsonObject
                {
                    ["type"] = "string",
                    ["enum"] =
                        new JsonArray([.. AgentKinds.All.Select(agent => JsonValue.Create(AgentKinds.Code(agent)))]),
                    ["description"] = "Which agent does the work."
                },
                ["folder"] = Text("Full path of the existing folder it works in, usually the project's root."),
                ["prompt"] = Text(prompt),
                ["subscription"] = Text("Id or name of the subscription (list_targets). Left out: the agent's default."),
                ["configuration"] =
                    Text("Id or name of the launch configuration (list_targets). Left out: the subscription's own.")
            },
            ["required"] = new JsonArray("agent", "folder", "prompt")
        };
    }

    /// <exception cref="RpcException">An argument is missing or of another shape.</exception>
    /// <exception cref="McpToolException">The folder is no full path.</exception>
    public static SessionArguments Read(RpcParams arguments)
    {
        var read = new SessionArguments(arguments.Get<AgentKind>("agent"), arguments.Get<string>("folder"),
            arguments.Get<string>("prompt"), arguments.Optional<string>("subscription"),
            arguments.Optional<string>("configuration"));
        return Path.IsPathFullyQualified(read.Folder)
            ? read
            : throw new McpToolException($"The folder must be a full path of this system, not \"{read.Folder}\".");
    }

    /// <summary>The launch they ask for, and its subscription.</summary>
    /// <exception cref="McpToolException">The subscription or the configuration is unknown.</exception>
    public (LaunchRequest Request, Account Account) Resolve(Targets targets)
    {
        var account = targets.Subscription(Agent, Subscription);
        var config = targets.Configuration(Agent, account.MachineId, Configuration);
        return (new LaunchRequest(Folder, account.Id, null, Agent, ConfigId: config?.Id) { MachineId = account.MachineId }, account);
    }

    private static JsonObject Text(string description)
    {
        return new JsonObject { ["type"] = "string", ["description"] = description };
    }
}
