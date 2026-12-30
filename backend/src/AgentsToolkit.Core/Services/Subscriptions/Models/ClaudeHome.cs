using AgentsToolkit.Core.Services.Agents.Claude;

namespace AgentsToolkit.Core.Services.Subscriptions.Models;

/// <summary>
///     A Claude configuration folder and the subscription whose login it holds: the main one (~/.claude, which a token
///     subscription runs on too) or one in a folder of its own. Its sessions, transcripts and history live there.
/// </summary>
public sealed record ClaudeHome(string AccountId, ClaudePaths Paths);
