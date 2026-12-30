using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Folders;

public sealed partial class MutagenPage : UserControl
{
    private MutagenViewModel? _viewModel;

    public MutagenPage()
    {
        InitializeComponent();
    }

    /// <summary>The page's view model; set once by the settings view.</summary>
    public MutagenViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The Mutagen page has no view model yet.");
        set
        {
            _viewModel = value;
            Bindings.Update();
        }
    }
}
