using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Machines;
using Traika.WinUI.Components.Subscriptions.ViewModels;
using Windows.Foundation;

namespace Traika.WinUI.Components.Subscriptions;

public sealed partial class AddSubscriptionView : UserControl
{
    /// <summary>Add machine's size: a new server's steps run in this window.</summary>
    public static readonly Size WindowSize = AddMachineView.WindowSize;

    public AddSubscriptionView(AddSubscriptionViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        viewModel.PropertyChanged += OnViewModelChanged;
        Unloaded += (_, _) => viewModel.PropertyChanged -= OnViewModelChanged;
        ShowServer();
    }

    public AddSubscriptionViewModel ViewModel { get; }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AddSubscriptionViewModel.Server)) ShowServer();
    }

    /// <summary>A new server's steps: Add machine's view for its view model (its password box with it).</summary>
    private void ShowServer()
    {
        ServerHost.Child = ViewModel.Server is { } server ? new AddMachineView(server) : null;
    }
}
