namespace AgentsToolkit.Core.Services.StatusLine.Models;

/// <summary>One rate-limit window as Claude Code reports it to the status line.</summary>
public sealed record RateWindow(double UsedPercentage, DateTimeOffset ResetsAt);