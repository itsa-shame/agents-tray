using AgentsToolkit.WinUI.Common.Platform;

namespace AgentsToolkit.WinUI.Components.Menus.Models;

/// <summary>
///     The card's "New agent in" menu (FolderMenu): the folders to start in, which a search narrows and each of which but
///     the default can be hidden, then the rest of the menu (Choose folder…, the default folder, a tile's configuration and
///     launch method).
/// </summary>
/// <param name="SearchPlaceholder">The search box's hint.</param>
/// <param name="HideTip">The hide button's tooltip.</param>
/// <param name="NoMatch">What the list says when the search leaves no folder.</param>
public sealed record FolderMenuModel(
    IReadOnlyList<FolderMenuRow> Folders,
    IReadOnlyList<MenuEntry> Rest,
    string SearchPlaceholder,
    string HideTip,
    string NoMatch);

/// <summary>A folder of the menu: the default one first (bold, never hidden).</summary>
/// <param name="Hide">Leaves the folder out of "New agent in" (saved at once); null for the default folder.</param>
public sealed record FolderMenuRow(string Folder, bool IsDefault, Action Start, Action? Hide);
