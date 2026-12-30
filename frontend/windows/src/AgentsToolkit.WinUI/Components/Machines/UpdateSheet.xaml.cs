using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Machines;

public sealed partial class UpdateSheet : UserControl
{
    public UpdateSheet(UpdateSheetViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        UpdateSteps.ViewModel = viewModel.Machines.UpdateRun;
    }

    public UpdateSheetViewModel ViewModel { get; }
}
