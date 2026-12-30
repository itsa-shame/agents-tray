namespace AgentsToolkit.Core.Services.StatusLine.Models;

/// <summary>One quota bucket (for example <c>gemini-5h</c>, <c>3p-weekly</c>): the share left and when it resets.</summary>
public sealed record AgyQuotaBucket(string Id, double RemainingFraction, DateTimeOffset? ResetsAt, bool Disabled);