using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.History.ViewModels;

/// <summary>
///     A tab of the session search: every folder (<see cref="Folder" /> null) or one project folder; a pinned one
///     shows a pin.
/// </summary>
public sealed record SearchTabItem(
    string? Folder,
    string Label,
    string CountText,
    bool IsSelected,
    bool IsPinned,
    ICommand Select,
    ICommand Menu);