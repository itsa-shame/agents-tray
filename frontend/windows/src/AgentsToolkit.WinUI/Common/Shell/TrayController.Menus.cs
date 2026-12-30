using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Components.Menus;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>The card's menus: what the view model asks for, built from the shared menu model (<see cref="TrayMenus" />).</summary>
internal sealed partial class TrayController
{
    /// <summary>Hooks the card's menu requests; called once the card exists.</summary>
    private void WireCard()
    {
        _viewModel.SettingsRequested += (_, _) => ShowSettings();
        _viewModel.InstallationsRequested += (_, _) => ShowSettingsPage(SettingsPageId.Versions);
        _viewModel.AddMenuRequested += (_, _) => ShowCardMenu(TrayMenus.AddSubscription(OpenAddSubscriptionWindow));
        _viewModel.ViewMenuRequested += (_, _) => ShowCardMenu(
            TrayMenus.SubscriptionViews(_state.Texts, _viewModel.TileMode, _viewModel.ChooseView,
                _viewModel.HiddenTileCount, _viewModel.ShowAllTiles, ShowTileSettings));
        _viewModel.TileMenuRequested += (_, key) => ShowCardMenu(
            TrayMenus.Tile(_state.Texts, _viewModel.LookOf(key), () => _viewModel.HideTile(key),
                color => _viewModel.SetTileColor(key, color), ShowTileSettings, TileConfigMenu(key),
                TileLaunchMenu(key),
                _state.Config.Browsers.For(key) is { } profile ? () => _actions.OpenBrowser(profile) : null));
        _viewModel.ConfigMenuRequested += (_, key) => ShowCardMenu(TileConfigMenu(key));
        _viewModel.FoldersMenuRequested += (_, _) => ShowFoldersMenu();
    }

    /// <summary>One of the card's menus at the pointer; a click on another app hides the card with it.</summary>
    private void ShowCardMenu(IReadOnlyList<MenuEntry> menu)
    {
        if (_view is not null) CardMenus.Show(menu, _view.MenuAnchor(), _view.LastPointer);
    }

    /// <summary>"Tile settings…" in the view menu and a tile's menu: the settings on their tiles page.</summary>
    private void ShowTileSettings()
    {
        ShowSettingsPage(SettingsPageId.Tiles);
    }

    /// <summary>
    ///     The arrow next to "New agent": the folders to start the selected tile's agent in, searched and hidden in place
    ///     (FolderMenu); a hidden folder is saved at once.
    /// </summary>
    private void ShowFoldersMenu()
    {
        if (_viewModel.SelectedTile is not { } tile || _view is null) return;

        var model = TrayMenus.FolderMenu(_state.Config, _viewModel.RecentFolders, _state.Texts,
            new FolderMenuActions(folder => _actions.NewAgent(tile, folder), () => _ = _actions.ChooseFolderAsync(tile),
                _actions.PinFolder, () => _ = _actions.ChoosePinnedFolderAsync())
            {
                Configurations = TileConfigMenu(tile.Key),
                LaunchMethods = TileLaunchMenu(tile.Key)
            },
            folder => _actions.SetHiddenFolders(_state.Config.HiddenFolders.Hide(folder)));
        FolderMenu.Show(model, _view.MenuAnchor(), _view.LastPointer);
    }

    /// <summary>
    ///     A tile's "Configuration" entries: its own choice of its agent's configurations (a server's subscription among
    ///     the server's), saved at once; <paramref name="key" /> is the tile's subscription key.
    /// </summary>
    private IReadOnlyList<MenuEntry> TileConfigMenu(string key)
    {
        if (_viewModel.TileOf(key) is not { } tile) return [];

        return TrayMenus.TileConfig(_state.Texts, _state.LaunchConfigsOf(tile.MachineId, tile.Agent), tile.Id,
            choice => _actions.SetSubscriptionConfig(tile.MachineId, tile.Agent, tile.Id, choice),
            () => ShowSettingsPage(SettingsPageId.Configurations));
    }

    /// <summary>A tile's "Launch in" entries: its own launch method, saved at once; null while the apps are not known.</summary>
    private IReadOnlyList<MenuEntry>? TileLaunchMenu(string key)
    {
        if (_viewModel.LaunchApps is not { } apps || _viewModel.TileOf(key) is not { } tile) return null;

        return TrayMenus.TileLaunch(_state.Texts, apps, _state.Config.LaunchMethods, tile.Agent, tile.Key,
            choice => _actions.SetSubscriptionLaunch(tile.MachineId, tile.Agent, tile.Id, choice),
            () =>
            {
                ShowSettingsPage(SettingsPageId.Method);
                _viewModel.Settings.ShowMethodsOf(tile.Agent, tile.Key);
            });
    }
}
