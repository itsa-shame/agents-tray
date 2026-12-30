using AgentsToolkit.WinUI.Components.Mcp.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Mcp;

public sealed partial class TokenSheet : UserControl
{
    public TokenSheetViewModel ViewModel { get; }

    public TokenSheet(TokenSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}
