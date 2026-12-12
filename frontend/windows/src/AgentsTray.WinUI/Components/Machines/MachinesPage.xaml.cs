using AgentsTray.WinUI.Components.Machines.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Components.Machines;

public sealed partial class MachinesPage : UserControl
{
    private MachinesViewModel? _viewModel;

    public MachinesPage()
    {
        InitializeComponent();
    }

    /// <summary>The page's view model; set once by the settings view.</summary>
    public MachinesViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The machines page has no view model yet.");
        set
        {
            _viewModel = value;
            UpdateSteps.ViewModel = value.UpdateRun;
            FolderDetails.ViewModel = value.FolderDetails;
            Bindings.Update();
        }
    }
}
