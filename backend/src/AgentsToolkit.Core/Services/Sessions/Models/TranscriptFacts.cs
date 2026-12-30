namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <param name="Cwd">The newest folder the session worked in.</param>
/// <param name="StartCwd">The folder the session started in (where it is resumed).</param>
/// <param name="FirstPrompt">The first prompt the user typed (searched next to the title).</param>
public sealed record TranscriptFacts(
    long? UsedTokens,
    string? Model,
    string AiTitle,
    string? Cwd,
    DateTimeOffset? LastTimestamp,
    string? LastPrompt,
    string? StartCwd = null,
    string? FirstPrompt = null)
{
    public static readonly TranscriptFacts Empty = new(null, null, "", null, null, null);
}