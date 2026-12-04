using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Subscriptions.Abstractions;
using AgentsTray.Core.Services.Subscriptions.Models;

namespace AgentsTray.Core.Services.Agents.Claude;

/// <summary>Claude Code's subscriptions besides the main one are setup tokens, not folders: nothing to copy.</summary>
public sealed class ClaudeSubscriptions : IAgentSubscriptions
{
    public string? MainFolder => null;

    public IReadOnlyList<SeedItem> SeedItems => [];

    public IReadOnlyList<SeedItem> SeedChoices()
    {
        return [];
    }

    public IReadOnlyList<SeedItem> Seed(string folder, IReadOnlyCollection<SeedItem> items, TrayCli cli)
    {
        throw new InvalidOperationException("Claude subscriptions are tokens, not folders.");
    }
}