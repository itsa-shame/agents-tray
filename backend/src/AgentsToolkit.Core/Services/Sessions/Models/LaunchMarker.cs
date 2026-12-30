namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>Written by the CLI for each claude process it starts, so the card knows the subscription at once.</summary>
public sealed record LaunchMarker(int Pid, string AccountId, DateTimeOffset StartedAt);