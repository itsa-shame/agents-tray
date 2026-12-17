using AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Components.Settings.Sheets;

public sealed partial class TransferSheet : UserControl
{
    public TransferSheet(TransferSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public TransferSheetViewModel ViewModel { get; }
}
