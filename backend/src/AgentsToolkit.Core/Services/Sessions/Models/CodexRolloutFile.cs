namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>A rollout file and the thread id in its name.</summary>
public sealed record CodexRolloutFile(string Path, string ThreadId, DateTime LastWriteUtc, long Length);