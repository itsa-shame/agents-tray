using AgentsToolkit.Core.Services.Agents.Codex;

namespace AgentsToolkit.Core.Services.Subscriptions.Models;

/// <summary>A Codex subscription and the Codex folder (CODEX_HOME) its login, sessions and history live in.</summary>
public sealed record CodexHome(string AccountId, CodexPaths Paths);