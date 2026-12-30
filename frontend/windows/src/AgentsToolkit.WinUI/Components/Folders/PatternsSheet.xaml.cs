using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Folders;

public sealed partial class PatternsSheet : UserControl
{
    public PatternsSheet(PatternsSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public PatternsSheetViewModel ViewModel { get; }
}
