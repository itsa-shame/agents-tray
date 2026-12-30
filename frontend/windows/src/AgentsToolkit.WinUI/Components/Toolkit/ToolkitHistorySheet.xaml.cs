using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Toolkit;

public sealed partial class ToolkitHistorySheet : UserControl
{
    public ToolkitHistorySheetViewModel ViewModel { get; }

    public ToolkitHistorySheet(ToolkitHistorySheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}
