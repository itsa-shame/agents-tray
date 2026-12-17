using AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Components.Settings.Sheets;

public sealed partial class SyncSheet : UserControl
{
    public SyncSheet(SyncSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public SyncSheetViewModel ViewModel { get; }
}
