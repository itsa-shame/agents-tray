using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Memory.ViewModels;

namespace Traika.WinUI.Components.Memory;

public sealed partial class MemoryImportSheet : UserControl
{
    public MemoryImportSheet(MemoryImportSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public MemoryImportSheetViewModel ViewModel { get; }
}
