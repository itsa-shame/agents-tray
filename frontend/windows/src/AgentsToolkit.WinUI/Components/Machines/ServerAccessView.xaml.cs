using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Components.Machines;

public sealed partial class ServerAccessView : UserControl
{
    /// <summary>The window's size in device-independent units: about eight choices in sight.</summary>
    public static readonly Size WindowSize = new(520, 560);

    public ServerAccessView(ServerAccessViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ServerAccessViewModel ViewModel { get; }
}
