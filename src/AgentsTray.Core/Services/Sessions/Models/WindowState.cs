namespace AgentsTray.Core.Services.Sessions.Models;

/// <summary>A rate-limit window as the card shows it; a window past its reset time reads as reset.</summary>
public sealed record WindowState(double Percent, DateTimeOffset? ResetsAt, bool IsReset);