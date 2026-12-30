using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>A sync's preview or result as the settings get it: the report, or why there is none (its error text).</summary>
public sealed record SyncAnswer(SyncReport? Report, string? Error);
