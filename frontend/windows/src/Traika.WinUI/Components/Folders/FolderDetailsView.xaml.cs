using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Folders.ViewModels;

namespace Traika.WinUI.Components.Folders;

public sealed partial class FolderDetailsView : UserControl
{
    private FolderDetailsViewModel? _viewModel;

    public FolderDetailsView()
    {
        InitializeComponent();
    }

    /// <summary>The mapping's details; set once by the folder sync page.</summary>
    public FolderDetailsViewModel ViewModel
    {
        get => _viewModel ?? throw new InvalidOperationException("The folder details have no view model yet.");
        set
        {
            _viewModel = value;
            Bindings.Update();
        }
    }
}
