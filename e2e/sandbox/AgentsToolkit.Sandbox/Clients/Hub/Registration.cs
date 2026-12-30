namespace AgentsToolkit.Sandbox.Clients.Hub;

/// <summary>The hub's answer to a registration: the agent's id there and the commands waiting for it.</summary>
public sealed record Registration(string Id, IReadOnlyList<AgentCommand> Commands)
{
    public static Registration Offline { get; } = new("", []);
}
