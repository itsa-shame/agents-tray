using System.Windows.Input;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.UI.Common;

namespace AgentsTray.UI.Components.Settings.ViewModels.Editors;

/// <summary>One check box of a new subscription's form: an item to copy from the agent's main folder (checked at first).</summary>
public sealed class SeedChoice : ObservableObject
{
    private bool _isChecked = true;

    public SeedChoice(SeedItem item, string text)
    {
        Item = item;
        Text = text;
        ToggleCommand = new Command(() => IsChecked = !IsChecked);
    }

    public SeedItem Item { get; }

    public string Text { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set => Set(ref _isChecked, value);
    }

    public ICommand ToggleCommand { get; }
}