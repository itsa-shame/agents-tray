namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>A rate-limit window as Codex records it: percent used, window length, reset time.</summary>
public sealed record CodexRateWindow(double UsedPercent, int WindowMinutes, DateTimeOffset ResetsAt);