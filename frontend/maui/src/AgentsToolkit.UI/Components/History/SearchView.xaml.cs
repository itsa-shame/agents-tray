using AgentsToolkit.UI.Components.History.ViewModels;

namespace AgentsToolkit.UI.Components.History;

public partial class SearchView : ContentView
{
    private SessionSearchViewModel? _viewModel;

    public SearchView()
    {
        InitializeComponent();
    }

    /// <summary>The title row with its close button; a window has its own title bar instead.</summary>
    public bool ShowHeader
    {
        get => Header.IsVisible;
        set => Header.IsVisible = value;
    }

    /// <summary>Puts the caret in the query field, so typing starts the search right away.</summary>
    public void FocusQuery()
    {
        QueryBox.Focus();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_viewModel is not null) _viewModel.PageChanged -= OnPageChanged;

        _viewModel = BindingContext as SessionSearchViewModel;
        if (_viewModel is not null) _viewModel.PageChanged += OnPageChanged;
    }

    /// <summary>Another page starts at its top, not where the last one was scrolled to.</summary>
    private void OnPageChanged(object? sender, EventArgs e)
    {
        _ = ResultsScroll.ScrollToAsync(0, 0, false);
    }
}