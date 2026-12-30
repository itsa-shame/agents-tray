using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.MachineHost.Launch;

/// <summary>
///     What an agent's call is checked against, whatever its entry in the agent's settings still says
///     (docs/mcp-tokens/PLAN.md). The messages are read by the agent, which tells the user.
/// </summary>
public static class AgentPermissions
{
    private const string Where = "(the Agents Toolkit's settings, Agents > MCP server)";

    /// <summary>What the token given allows.</summary>
    /// <exception cref="BackendException">No token was given, or the user has deleted it.</exception>
    public static AgentSessions OfToken(AppConfig config, string? token)
    {
        return config.AgentTokens.Find(config.AgentTokenSecrets.Match(token))?.Allowed ??
               throw new BackendException(BackendErrorCode.Unsupported, string.IsNullOrEmpty(token)
                   ? $"This agent has no token. The user can give its subscription one {Where}; a session started before that has to be started again."
                   : $"The user has deleted this agent's token. They can give its subscription another one {Where}; the session has to be started again after that.");
    }

    /// <param name="send">The call also asks to send the prompt.</param>
    /// <exception cref="BackendException">The user has not allowed it.</exception>
    public static void RequireOpen(AgentSessions allowed, bool send)
    {
        Require(allowed.Open, "open sessions of other agents");
        if (send) Require(allowed.Send, "send the prompt of a session it opens; without \"send\" the prompt waits for the user");
    }

    /// <exception cref="BackendException">The user has not allowed it.</exception>
    public static void RequireHeadless(AgentSessions allowed)
    {
        Require(allowed.Headless, "run other agents without a terminal");
    }

    private static void Require(bool allowed, string what)
    {
        if (!allowed)
            throw new BackendException(BackendErrorCode.Unsupported,
                $"The user has not allowed this agent to {what} {Where}.");
    }
}
