using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Components.Memory;

public sealed partial class MemoryBrowserView : UserControl
{
    /// <summary>The window's size in device-independent units: the list beside a page's text at a readable width.</summary>
    public static readonly Size WindowSize = new(1040, 700);

    public MemoryBrowserView(MemoryBrowserViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        // Another page starts at its top, not where the last one was scrolled to.
        viewModel.Open.PageChanged += OnPageChanged;
        Unloaded += (_, _) => viewModel.Open.PageChanged -= OnPageChanged;
    }

    public MemoryBrowserViewModel ViewModel { get; }

    /// <summary>Puts the caret in the search field, so typing starts the search right away.</summary>
    public void FocusQuery()
    {
        QueryBox.Focus(FocusState.Programmatic);
    }

    private void OnPageChanged(object? sender, EventArgs e)
    {
        BodyScroll.ChangeView(null, 0, null, true);
        MarkdownScroll.ChangeView(null, 0, null, true);
    }
}
