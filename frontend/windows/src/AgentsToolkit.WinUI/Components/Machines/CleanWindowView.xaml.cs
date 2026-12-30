using System.Windows.Input;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Components.Machines;

public sealed partial class CleanWindowView : UserControl
{
    /// <summary>The window's size in device-independent units: the choices, then the run's steps and output.</summary>
    public static readonly Size WindowSize = new(600, 560);

    public CleanWindowView(CleanMachineViewModel viewModel, ICommand close)
    {
        ViewModel = viewModel;
        CloseCommand = close;
        InitializeComponent();
        Clean.ViewModel = viewModel;
    }

    public CleanMachineViewModel ViewModel { get; }

    public ICommand CloseCommand { get; }
}
