namespace AgentsToolkit.Domain.Config;

/// <summary>
///     What agents may do with other agents through the tray's MCP server (docs/open-session/PLAN.md); nothing until the
///     user allows it. While something is allowed, the server stands in every subscription's settings on this computer.
/// </summary>
/// <param name="Open">Open a session with a prompt typed into its input, which the user sends.</param>
/// <param name="Headless">Run an agent without a terminal: the prompt is sent at once and spends the subscription's limit.</param>
public sealed record AgentSessions(bool Open, bool Headless)
{
    public bool Any => Open || Headless;

    public static readonly AgentSessions None = new(false, false);
}
