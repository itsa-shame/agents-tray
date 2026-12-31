using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Machines.ViewModels;

namespace Traika.WinUI.Components.Machines;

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
