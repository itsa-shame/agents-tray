using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Toolkit.ViewModels;

namespace Traika.WinUI.Components.Toolkit;

public sealed partial class ToolkitMergeSheet : UserControl
{
    public ToolkitMergeSheetViewModel ViewModel { get; }

    public ToolkitMergeSheet(ToolkitMergeSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}
