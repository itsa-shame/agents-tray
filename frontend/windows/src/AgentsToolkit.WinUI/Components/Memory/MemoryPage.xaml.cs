using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Memory;

public sealed partial class MemoryPage : UserControl
{
    private MemoryViewModel? _viewModel;

    public MemoryPage()
    {
        InitializeComponent();
    }

    /// <summary>The page's view model; set once by the settings view.</summary>
    public MemoryViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The Memory page has no view model yet.");
        set
        {
            _viewModel = value;
            Bindings.Update();
        }
    }
}
