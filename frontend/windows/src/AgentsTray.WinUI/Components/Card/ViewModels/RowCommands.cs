using System.Windows.Input;

namespace AgentsTray.WinUI.Components.Card.ViewModels;

/// <summary>
///     The commands rows bind to. One shared instance, so row items compare equal across refreshes
///     (and are not rebuilt) while their data stays the same.
/// </summary>
public sealed class RowCommands(
    ICommand removeAccount,
    ICommand focus,
    ICommand openFolder,
    ICommand stop,
    ICommand resume,
    ICommand selectAccount,
    ICommand tileMenu,
    ICommand configMenu,
    ICommand togglePin,
    ICommand resolve)
{
    public ICommand RemoveAccount { get; } = removeAccount;
    public ICommand Focus { get; } = focus;
    public ICommand OpenFolder { get; } = openFolder;
    public ICommand Stop { get; } = stop;
    public ICommand Resume { get; } = resume;

    /// <summary>Shows a subscription's details under the tiles (its id as the parameter).</summary>
    public ICommand SelectAccount { get; } = selectAccount;

    /// <summary>A right click on a tile: its menu (hide, background, tile settings), its id as the parameter.</summary>
    public ICommand TileMenu { get; } = tileMenu;

    /// <summary>The configuration in a tile's details: the menu to change it, the tile's id as the parameter.</summary>
    public ICommand ConfigMenu { get; } = configMenu;

    /// <summary>Pins a finished session to the top of Recent, or unpins it (its row as the parameter).</summary>
    public ICommand TogglePin { get; } = togglePin;

    /// <summary>A server's session's conflicts mark: the settings open on its folder (its row as the parameter).</summary>
    public ICommand Resolve { get; } = resolve;
}