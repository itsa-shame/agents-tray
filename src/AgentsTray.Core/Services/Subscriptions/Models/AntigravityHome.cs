using AgentsTray.Core.Services.Agents.Antigravity;

namespace AgentsTray.Core.Services.Subscriptions.Models;

/// <summary>An Antigravity subscription and the folder (--gemini_dir) its login, conversations and settings live in.</summary>
public sealed record AntigravityHome(string AccountId, AntigravityPaths Paths);