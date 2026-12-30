namespace AgentsToolkit.Domain.Config;

/// <summary>
///     What an agent may do with other agents through the tray's MCP server (docs/open-session/PLAN.md); nothing until the
///     user allows it. On this computer each token says it for the agents that have it (<see cref="Tokens.AgentToken" />);
///     a server's agents have what the computer that links it told the server.
/// </summary>
/// <param name="Open">Open a session with a prompt typed into its input, which the user sends.</param>
/// <param name="Headless">Run an agent without a terminal: the prompt is sent at once and spends the subscription's limit.</param>
/// <param name="Send">Also send the prompt of a session it opens, in its terminal. Nothing without <paramref name="Open" />.</param>
public sealed record AgentSessions(bool Open, bool Headless, bool Send = false)
{
    public bool Any => Open || Headless;

    public static readonly AgentSessions None = new(false, false);

    /// <summary>Without a right that says nothing: who may not open a session cannot send its prompt.</summary>
    public AgentSessions Normalized()
    {
        return Send && !Open ? this with { Send = false } : this;
    }

    /// <summary>What either allows.</summary>
    public AgentSessions Or(AgentSessions other)
    {
        return new AgentSessions(Open || other.Open, Headless || other.Headless, Send || other.Send);
    }
}
