using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Toolkit.ViewModels;

namespace Traika.WinUI.Components.Toolkit;

public sealed partial class ToolkitClearSheet : UserControl
{
    public ToolkitClearSheetViewModel ViewModel { get; }

    public ToolkitClearSheet(ToolkitClearSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}
