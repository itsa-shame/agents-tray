using System.Windows.Input;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>A background to pick for the selected row; the row's current one is ringed.</summary>
public sealed record TileSwatch(TileColor Color, string Name, bool IsChecked, ICommand Choose)
{
    public bool IsNone => Color == TileColor.None;
}