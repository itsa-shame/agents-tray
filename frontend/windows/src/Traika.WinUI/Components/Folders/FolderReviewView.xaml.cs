using Microsoft.UI.Xaml.Controls;
using Traika.WinUI.Components.Folders.ViewModels;
using Windows.Foundation;

namespace Traika.WinUI.Components.Folders;

public sealed partial class FolderReviewView : UserControl
{
    /// <summary>The window's size in device-independent units: a repository's rules and the CRLF question in sight.</summary>
    public static readonly Size WindowSize = new(640, 640);

    public FolderReviewView(FolderReviewViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public FolderReviewViewModel ViewModel { get; }
}
