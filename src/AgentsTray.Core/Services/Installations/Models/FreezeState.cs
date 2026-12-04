namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>Whether an agent's updates are frozen, and the files or keys that say so (for the settings page's help).</summary>
public sealed record FreezeState(bool IsFrozen, IReadOnlyList<string> Places);