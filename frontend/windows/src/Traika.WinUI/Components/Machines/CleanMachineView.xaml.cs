using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Machines.ViewModels;

namespace Traika.WinUI.Components.Machines;

public sealed partial class CleanMachineView : UserControl
{
    private CleanMachineViewModel? _viewModel;

    public CleanMachineView()
    {
        InitializeComponent();
    }

    /// <summary>The clean this view shows; set by the window or by Add machine's check step.</summary>
    public CleanMachineViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The clean view has no view model yet.");
        set
        {
            _viewModel = value;
            Steps.ViewModel = value.Run;
            Bindings.Update();
        }
    }
}
