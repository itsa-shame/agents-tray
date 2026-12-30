using System.Windows.Input;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     One check box of a copy list (a new subscription's form, a sync with the master): an item of the agent's folders.
///     Skills and rules are ticked at first (<see cref="TickedAtFirst" />).
/// </summary>
public sealed class SeedChoice : ObservableObject
{
    private bool _isChecked;

    public SeedChoice(SeedItem item, string text, Action? toggled = null)
    {
        Item = item;
        Text = text;
        _isChecked = TickedAtFirst(item);
        ToggleCommand = new RelayCommand(() =>
        {
            IsChecked = !IsChecked;
            toggled?.Invoke();
        });
    }

    public SeedItem Item { get; }

    public string Text { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set => Set(ref _isChecked, value);
    }

    public ICommand ToggleCommand { get; }

    /// <summary>Skills and rules; Antigravity has neither, so its few items (settings, MCP servers) all are.</summary>
    public static bool TickedAtFirst(SeedItem item)
    {
        return item.Key.EndsWith("-skills", StringComparison.Ordinal) ||
               item.Key.EndsWith("-rules", StringComparison.Ordinal) ||
               item.Key.StartsWith("agy-", StringComparison.Ordinal);
    }
}
