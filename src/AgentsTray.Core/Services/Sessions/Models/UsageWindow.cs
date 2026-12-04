namespace AgentsTray.Core.Services.Sessions.Models;

/// <summary>One limit of a subscription; <paramref name="Group" /> names a model pool (Antigravity), null otherwise.</summary>
public sealed record UsageWindow(LimitWindow Window, string? Group, WindowState State);