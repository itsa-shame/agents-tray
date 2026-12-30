using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Card.ViewModels;

/// <summary>A page's dot under the tiles (more than four): the current one in the accent; a click turns to it.</summary>
public sealed record PageDot(int Index, bool IsCurrent, ICommand Go);