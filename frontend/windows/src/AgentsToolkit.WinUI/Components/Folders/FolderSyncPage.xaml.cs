using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.Components.Folders;

public sealed partial class FolderSyncPage : UserControl
{
    private FolderSyncViewModel? _viewModel;

    public FolderSyncPage()
    {
        InitializeComponent();
    }

    /// <summary>The page's view model; set once by the settings view.</summary>
    public FolderSyncViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The folder sync page has no view model yet.");
        set
        {
            _viewModel = value;
            FolderDetails.ViewModel = value.Details;
            Bindings.Update();
        }
    }
}
