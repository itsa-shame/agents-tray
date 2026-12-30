using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Memory;

public sealed partial class MemoryImportSheet : UserControl
{
    public MemoryImportSheet(MemoryImportSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public MemoryImportSheetViewModel ViewModel { get; }
}
