using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Card.ViewModels;

/// <summary>A row of subscription tiles.</summary>
public sealed record TileRowItem(ValueList<AccountItem> Tiles)
{
    /// <summary>A row of icons: the narrower gap that spreads eight of them across the area.</summary>
    public bool Icons => Tiles.FirstOrDefault()?.Icon == true;
}