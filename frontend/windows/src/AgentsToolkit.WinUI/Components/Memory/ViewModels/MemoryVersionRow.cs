using System.Windows.Input;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>A row over the open page's text in the memory browser: the page as it is now, or a version and what it changed.</summary>
public sealed class MemoryVersionRow : ObservableObject
{
    /// <summary>The version whose change the row shows; null for the page's present text.</summary>
    public string? VersionId { get; }

    /// <summary>"25.12.2026 20:53 · Claude · Work", or "The page now".</summary>
    public string Text { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    /// <summary><c>memory-version:&lt;id&gt;</c>; <c>memory-version:now</c> for the present text.</summary>
    public string AutomationId => "memory-version:" + (VersionId ?? "now");

    public ICommand SelectCommand { get; }

    private bool _isSelected;

    public MemoryVersionRow(string? versionId, string text, Action<MemoryVersionRow> select)
    {
        VersionId = versionId;
        Text = text;
        SelectCommand = new RelayCommand(() => select(this));
    }
}
