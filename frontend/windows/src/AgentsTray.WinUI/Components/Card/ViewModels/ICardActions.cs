using AgentsTray.Domain.Config;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels;

namespace AgentsTray.WinUI.Components.Card.ViewModels;

/// <summary>What the card (and its settings) does when its buttons are used; implemented by the shell's AgentActions.</summary>
public interface ICardActions : ISettingsActions
{
    /// <summary>Starts the tile's agent (Claude on that subscription) in the folder (the default folder when null).</summary>
    void NewAgent(AccountRow tile, string? folder);

    void Resume(RecentRow row);
    Task FocusAsync(SessionRow row);
    void OpenFolder(string? folder);
    Task StopAsync(SessionRow row);

    /// <summary>
    ///     The view menu under "+", or a limit reached: the subscriptions as tiles, icons or a list (saved in
    ///     the settings).
    /// </summary>
    void SetSubscriptionView(TileMode view);

    /// <summary>A tile's menu: hides the tile or changes its background (saved at once).</summary>
    void SetTileLook(string? machineId, string id, TileLook look);

    /// <summary>"Show hidden tiles" in the view menu: every hidden tile back in the card.</summary>
    void ShowAllTiles();

    /// <summary>A recent session's pin: pins it to the top of Recent, or unpins it (saved at once).</summary>
    void TogglePinnedSession(RecentRow row);

    /// <summary>A history tab's menu: pins, unpins or hides a project folder (saved at once).</summary>
    void SetHistoryFolders(HistoryFolders folders);
}