using System.ComponentModel;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Components.Machines;

public sealed partial class AddMachineView : UserControl
{
    /// <summary>The window's size in device-independent units: the longest step (the server's form) without scrolling.</summary>
    public static readonly Size WindowSize = new(680, 600);

    public AddMachineView(AddMachineViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        Steps.ViewModel = viewModel.Run;
        // The password stays in the box: the view model reads it for the probe's call only, then clears it.
        viewModel.AttachPassword(() => PasswordInput.Password, () => PasswordInput.Password = "");
        viewModel.PropertyChanged += OnViewModelChanged;
        Unloaded += (_, _) => viewModel.PropertyChanged -= OnViewModelChanged;
    }

    public AddMachineViewModel ViewModel { get; }

    /// <summary>Clean first: its view is made when the clean is chosen (it needs its view model from the start).</summary>
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AddMachineViewModel.Clean)) return;

        CleanHost.Child = ViewModel.Clean is { } clean ? new CleanMachineView { ViewModel = clean } : null;
    }
}
