namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>Something a search finds: a page's title (<see cref="Key" /> null) or a marked section or row.</summary>
public sealed record SettingsEntry(SettingsPageId Page, string? Key, string Text);