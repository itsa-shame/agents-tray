using System.Windows.Input;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Components.Settings.Models;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the keymap tree: a folder (chevron, folder icon, name) or an action (its name, its keys as a key
///     cap, "Not set", or "Press keys…" while recording, and a problem under it when there is one).
/// </summary>
public sealed record ShortcutRow(
    ShortcutGroup Group,
    HotkeyAction? Action,
    string Title,
    string Keys,
    bool IsSet,
    bool IsRecording,
    string? Problem,
    bool IsMatch,
    bool IsSelected,
    bool IsExpanded,
    ICommand Toggle,
    ICommand Select,
    ICommand Record)
{
    public bool IsGroup => Action is null;
    public bool IsAction => Action is not null;
    public bool HasProblem => Problem is not null;
    public bool ShowKeys => IsAction && (IsSet || IsRecording);
    public bool ShowNotSet => IsAction && !IsSet && !IsRecording;
}