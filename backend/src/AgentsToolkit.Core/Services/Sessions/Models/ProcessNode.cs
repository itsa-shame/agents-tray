namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>A process in a snapshot: its id, its parent's id and when it started (null when unreadable).</summary>
public sealed record ProcessNode(int Pid, int? ParentId, DateTime? StartTime);