using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Toolkit;

public sealed partial class ToolkitClearSheet : UserControl
{
    public ToolkitClearSheetViewModel ViewModel { get; }

    public ToolkitClearSheet(ToolkitClearSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}
