using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Folders.ViewModels;

namespace Traika.WinUI.Components.Folders;

public sealed partial class PatternsSheet : UserControl
{
    public PatternsSheet(PatternsSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public PatternsSheetViewModel ViewModel { get; }
}
