namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>What the end of a rollout says about the session.</summary>
/// <param name="Busy">A turn runs (true), none does (false), or the tail does not show (null).</param>
public sealed record CodexTailFacts(
    bool? Busy,
    long? UsedTokens,
    long? WindowTokens,
    string? Model,
    CodexRateLimits? RateLimits,
    DateTimeOffset? LastTimestamp)
{
    public static readonly CodexTailFacts Empty = new(null, null, null, null, null, null);
}