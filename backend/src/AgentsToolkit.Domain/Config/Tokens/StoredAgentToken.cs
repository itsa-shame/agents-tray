namespace AgentsToolkit.Domain.Config.Tokens;

/// <summary>A token with its text, as the settings database keeps it.</summary>
public sealed record StoredAgentToken(AgentToken Token, string Secret)
{
    /// <summary>Without the text: this may end up in a log.</summary>
    public override string ToString()
    {
        return $"{nameof(StoredAgentToken)} {Token.Id}";
    }
}
