using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Settings.ViewModels.Sheets;

namespace Traika.WinUI.Components.Settings.Sheets;

public sealed partial class SyncSheet : UserControl
{
    public SyncSheet(SyncSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public SyncSheetViewModel ViewModel { get; }
}
