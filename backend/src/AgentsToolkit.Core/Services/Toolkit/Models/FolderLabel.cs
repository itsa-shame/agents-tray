namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>
///     A connected folder's names when a change of the set is recorded (docs/toolkit-history/PLAN.md, T2): a
///     subscription renamed or removed later still shows its name of that time.
/// </summary>
/// <param name="Subscription">The subscription's name.</param>
/// <param name="Machine">The server's name; null for this computer.</param>
public sealed record FolderLabel(string Subscription, string? Machine);
