using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Subscriptions.Models;

namespace AgentsTray.Core.Services.Subscriptions.Abstractions;

/// <summary>
///     What an agent brings to its subscriptions besides the main one: for an agent whose subscriptions live in folders
///     of their own (Codex, Antigravity), what a new folder can start with and how it is filled. An agent whose
///     subscriptions are tokens (Claude) has no items.
/// </summary>
public interface IAgentSubscriptions
{
    /// <summary>The agent's own folder: the main subscription's; null when its subscriptions are tokens (Claude).</summary>
    string? MainFolder { get; }

    /// <summary>Every item a new subscription's folder can start with, copied from the agent's own folder.</summary>
    IReadOnlyList<SeedItem> SeedItems { get; }

    /// <summary>The items there are to copy now: those the agent's own folder has.</summary>
    IReadOnlyList<SeedItem> SeedChoices();

    /// <summary>
    ///     Creates a new subscription's folder with the chosen items and what the app needs there; returns the items
    ///     copied. Throws <see cref="IOException" /> when a copy fails or is too large.
    /// </summary>
    IReadOnlyList<SeedItem> Seed(string folder, IReadOnlyCollection<SeedItem> items, TrayCli cli);
}