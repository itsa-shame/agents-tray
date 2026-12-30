namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>Which sections a search marks (their titles get the accent area behind them, a select its accent ring).</summary>
public sealed record SettingsHighlight(
    bool Language,
    bool DataFolder,
    bool Subscriptions,
    bool DefaultFolder,
    bool Terminal,
    bool TerminalApp,
    bool Shortcuts,
    bool TileView,
    bool Tiles,
    bool HistoryFolders,
    bool Installs,
    bool Freeze,
    bool Configurations,
    bool Methods,
    bool Mcp,
    bool Telemetry)
{
    public static SettingsHighlight From(IReadOnlySet<string> keys)
    {
        return new SettingsHighlight(
            keys.Contains(SettingsKeys.Language),
            keys.Contains(SettingsKeys.DataFolder),
            keys.Contains(SettingsKeys.Subscriptions),
            keys.Contains(SettingsKeys.DefaultFolder),
            keys.Contains(SettingsKeys.Terminal),
            keys.Contains(SettingsKeys.TerminalApp),
            keys.Contains(SettingsKeys.Shortcuts),
            keys.Contains(SettingsKeys.TileView),
            keys.Contains(SettingsKeys.Tiles),
            keys.Contains(SettingsKeys.HistoryFolders),
            keys.Contains(SettingsKeys.Installs),
            keys.Contains(SettingsKeys.Freeze),
            keys.Contains(SettingsKeys.Configurations),
            keys.Contains(SettingsKeys.Methods),
            keys.Contains(SettingsKeys.Mcp),
            keys.Contains(SettingsKeys.Telemetry));
    }
}