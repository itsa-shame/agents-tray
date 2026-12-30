using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Toolkit;

public sealed partial class ToolkitMergeSheet : UserControl
{
    public ToolkitMergeSheetViewModel ViewModel { get; }

    public ToolkitMergeSheet(ToolkitMergeSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}
