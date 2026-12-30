using System.Windows.Input;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>A choice of how the card shows the subscriptions: by their number (<see cref="Mode" /> null) or one view.</summary>
public sealed record ViewOption(TileMode? Mode, string Text, string Detail, bool IsChecked, ICommand Choose);