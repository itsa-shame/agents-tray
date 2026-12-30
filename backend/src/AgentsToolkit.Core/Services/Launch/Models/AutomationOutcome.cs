using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Core.Services.Launch.Models;

/// <summary>What one target answered; <paramref name="Status" /> is the OSStatus behind it, when there was one.</summary>
public sealed record AutomationOutcome(
    AutomationTarget Target,
    AutomationPermission Permission,
    int? Status,
    bool Asked,
    string? Error = null);