using System.Windows.Input;
using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>One answer of a conflict: its radio button and the value it keeps, to read.</summary>
public sealed class ToolkitVariantRow : ObservableObject
{
    public string ConflictId { get; }

    public string VariantId { get; }

    public string Label { get; }

    /// <summary>The value's text; null for a removal or a restore.</summary>
    public string? Body { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set => Set(ref _isChecked, value);
    }

    /// <summary><c>toolkit-variant:&lt;conflict&gt;:&lt;variant&gt;</c>.</summary>
    public string Id => $"toolkit-variant:{ConflictId}:{VariantId}";

    public ICommand ChooseCommand { get; }

    private bool _isChecked;

    public ToolkitVariantRow(string conflictId, string variantId, string label, string? body, Action<ToolkitVariantRow> chosen)
    {
        ConflictId = conflictId;
        VariantId = variantId;
        Label = label;
        Body = body;
        ChooseCommand = new RelayCommand(() => chosen(this));
    }
}
