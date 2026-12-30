using AgentsToolkit.WinUI.Components.History.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace AgentsToolkit.WinUI.Components.History;

public sealed partial class HistoryView : UserControl
{
    /// <summary>The window's size in device-independent units; room for the folder tabs and long titles.</summary>
    public static readonly Size WindowSize = new(720, 600);

    public HistoryView(SessionSearchViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        // Another page starts at its top, not where the last one was scrolled to.
        viewModel.PageChanged += OnPageChanged;
        Unloaded += (_, _) => viewModel.PageChanged -= OnPageChanged;
        // A tab's menu opens where it was right-clicked (the tab's own handler runs its command).
        AddHandler(RightTappedEvent, new RightTappedEventHandler((_, e) => LastPointer = e.GetPosition(this)), true);
    }

    public SessionSearchViewModel ViewModel { get; }

    /// <summary>Where the pointer last right-clicked a tab (its menu opens there).</summary>
    public Point? LastPointer { get; private set; }

    /// <summary>Puts the caret in the query field, so typing starts the search right away.</summary>
    public void FocusQuery()
    {
        QueryBox.Focus(FocusState.Programmatic);
    }

    private void OnPageChanged(object? sender, EventArgs e)
    {
        ResultsScroll.ChangeView(null, 0, null, true);
    }
}
