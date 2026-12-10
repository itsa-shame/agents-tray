using AgentsTray.Domain.Agents;
using AgentsTray.WinUI.Common.Platform;
using AgentsTray.WinUI.Components.Menus;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>The card's menus: what the view model asks for, built from the shared menu model (<see cref="TrayMenus" />).</summary>
internal sealed partial class TrayController
{
    /// <summary>Hooks the card's menu requests; called once the card exists.</summary>
    private void WireCard()
    {
        _viewModel.AddingChanged += (_, _) => ResizeLater();
        _viewModel.SettingsRequested += (_, _) => ShowSettings();
        _viewModel.InstallationsRequested += (_, _) => ShowSettingsPage(SettingsPageId.Versions);
        _viewModel.AddMenuRequested += (_, _) => ShowCardMenu(
            TrayMenus.AddSubscription(_last?.Installed ?? AgentKinds.All, _last?.SignedIn ?? [AgentKind.Claude],
                () => _viewModel.StartAddCommand.Execute(null), ShowAddFolder, _actions.SignIn));
        _viewModel.ViewMenuRequested += (_, _) => ShowCardMenu(
            TrayMenus.SubscriptionViews(_state.Texts, _viewModel.TileMode, _viewModel.ChooseView,
                _viewModel.HiddenTileCount, _viewModel.ShowAllTiles, ShowTileSettings));
        _viewModel.TileMenuRequested += (_, id) => ShowCardMenu(
            TrayMenus.Tile(_state.Texts, _viewModel.LookOf(id), () => _viewModel.HideTile(id),
                color => _viewModel.SetTileColor(id, color), ShowTileSettings, TileConfigMenu(id), TileLaunchMenu(id)));
        _viewModel.ConfigMenuRequested += (_, id) => ShowCardMenu(TileConfigMenu(id));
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

    /// <summary>A Codex or Antigravity subscription's form lives in the settings (agents page).</summary>
    private void ShowAddFolder(AgentKind agent)
    {
        ShowSettings();
        _viewModel.Settings.BeginAddFolder(agent);
    }

    /// <summary>The arrow next to "New agent": the folders to start the selected tile's agent in.</summary>
    private void ShowFoldersMenu()
    {
        if (_viewModel.SelectedTile is not { } tile) return;

        ShowCardMenu(TrayMenus.Folders(_state.Config, _viewModel.RecentFolders, _state.Texts,
            new FolderMenuActions(folder => _actions.NewAgent(tile, folder), () => _ = _actions.ChooseFolderAsync(tile),
                _actions.PinFolder, () => _ = _actions.ChoosePinnedFolderAsync())
            {
                Configurations = TileConfigMenu(tile.Id),
                LaunchMethods = TileLaunchMenu(tile.Id)
            }));
    }

    /// <summary>A tile's "Configuration" entries: its own choice of its agent's configurations, saved at once.</summary>
    private IReadOnlyList<MenuEntry> TileConfigMenu(string id)
    {
        var agent = _viewModel.Accounts.FirstOrDefault(item => item.Row.Id == id)?.Row.Agent ?? AgentKind.Claude;
        return TrayMenus.TileConfig(_state.Texts, _state.Config.LaunchConfigs.For(agent), id,
            choice => _actions.SetSubscriptionConfig(agent, id, choice),
            () => ShowSettingsPage(SettingsPageId.Configurations));
    }

    /// <summary>A tile's "Launch in" entries: its own launch method, saved at once; null while the apps are not known.</summary>
    private IReadOnlyList<MenuEntry>? TileLaunchMenu(string id)
    {
        if (_viewModel.LaunchApps is not { } apps) return null;

        var agent = _viewModel.Accounts.FirstOrDefault(item => item.Row.Id == id)?.Row.Agent ?? AgentKind.Claude;
        return TrayMenus.TileLaunch(_state.Texts, apps, _state.Config.LaunchMethods, agent, id,
            choice => _actions.SetSubscriptionLaunch(agent, id, choice),
            () =>
            {
                ShowSettingsPage(SettingsPageId.Method);
                _viewModel.Settings.ShowMethodsOf(agent, id);
            });
    }
}
