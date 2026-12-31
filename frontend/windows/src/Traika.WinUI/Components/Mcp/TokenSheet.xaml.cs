using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Mcp.ViewModels;

namespace Traika.WinUI.Components.Mcp;

public sealed partial class TokenSheet : UserControl
{
    public TokenSheetViewModel ViewModel { get; }

    public TokenSheet(TokenSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}
