using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Toolkit.ViewModels;

namespace Traika.WinUI.Components.Toolkit;

public sealed partial class ToolkitHistorySheet : UserControl
{
    public ToolkitHistorySheetViewModel ViewModel { get; }

    public ToolkitHistorySheet(ToolkitHistorySheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}
