using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Toolkit;

public sealed partial class ToolkitPage : UserControl
{
    /// <summary>The page's view model; set once by the settings view.</summary>
    public ToolkitViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The Toolkit page has no view model yet.");
        set
        {
            _viewModel = value;
            Bindings.Update();
        }
    }

    private ToolkitViewModel? _viewModel;

    public ToolkitPage()
    {
        InitializeComponent();
    }
}
