using System.Windows.Input;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;

namespace AgentsToolkit.WinUI.Components.Machines.Models;

/// <summary>One thing a server may have, with its box (ServerAccessViewModel).</summary>
public sealed class AccessChoice : ObservableObject
{
    /// <summary>Its automation id (<c>access-server:docs</c>).</summary>
    public string Id { get; }

    public string Text { get; }

    /// <summary>What to know before it is ticked; empty for none.</summary>
    public string Detail { get; }

    public bool IsChecked
    {
        get => _isChecked;
        private set => Set(ref _isChecked, value);
    }

    public ICommand ToggleCommand { get; }

    private bool _isChecked;

    public AccessChoice(string id, string text, string detail, bool isChecked)
    {
        Id = id;
        Text = text;
        Detail = detail;
        _isChecked = isChecked;
        ToggleCommand = new RelayCommand(() => IsChecked = !IsChecked);
    }
}
