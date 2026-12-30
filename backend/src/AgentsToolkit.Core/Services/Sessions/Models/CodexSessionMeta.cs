namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>The first line of a Codex rollout: which thread, where and when it started, who started it.</summary>
public sealed record CodexSessionMeta(string Id, string Cwd, DateTimeOffset StartedAt, bool IsUserThread);