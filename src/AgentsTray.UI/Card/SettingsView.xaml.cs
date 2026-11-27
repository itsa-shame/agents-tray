using System.ComponentModel;
using AgentsTray.UI.Controls;

namespace AgentsTray.UI.Card;

public partial class SettingsView : ContentView, ISelectHost
{
    private readonly ScrollReveal _reveal;
    private SettingsViewModel? _viewModel;
    private bool _inWindow;
    private bool _claudeFormShown;
    private bool _folderFormShown;

    public SettingsView()
    {
        InitializeComponent();
        _reveal = new ScrollReveal(PageScroll);
        Arrange();
    }

    /// <summary>
    /// In a window of its own: the tree and the page side by side, edge to edge, no header (the title bar
    /// names and closes it). In the card (the default): a header row, the pages as tabs above the page.
    /// </summary>
    public bool InWindow
    {
        get => _inWindow;
        set
        {
            _inWindow = value;
            Arrange();
        }
    }

    /// <summary>Puts the caret in the search box, so typing searches right away.</summary>
    public void FocusQuery() => QueryBox.Focus();

    /// <summary>A select's list is drawn on the layer over the whole view, under or above the box.</summary>
    public void ShowOptions(SelectBox box) => Popups.Show(box, Root);

    /// <summary>Closes a select's list; true when one was open.</summary>
    public bool DismissPopup() => Popups.Dismiss();

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelChanged;
        }

        _viewModel = BindingContext as SettingsViewModel;
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelChanged;
        }
    }

    /// <summary>
    /// A subscription form that opens ("+") is scrolled into sight. Only when it opens: the flags are raised on
    /// every refresh, and scrolling back each time would fight the user's own scrolling.
    /// </summary>
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_viewModel is not { } viewModel)
        {
            return;
        }

        if (e.PropertyName == nameof(SettingsViewModel.ShowAddForm))
        {
            _claudeFormShown = RevealWhenOpened(ClaudeForm, viewModel.ShowAddForm, _claudeFormShown);
        }
        else if (e.PropertyName == nameof(SettingsViewModel.ShowFolderAddForm))
        {
            _folderFormShown = RevealWhenOpened(FolderForm, viewModel.ShowFolderAddForm, _folderFormShown);
        }
    }

    private bool RevealWhenOpened(View form, bool shown, bool wasShown)
    {
        if (shown && !wasShown)
        {
            _reveal.Reveal(form);
        }

        return shown;
    }

    private void Arrange()
    {
        Header.IsVisible = !_inWindow;
        NavTree.IsVisible = _inWindow;
        NavTabs.IsVisible = !_inWindow;
        NavDivider.IsVisible = _inWindow;
        Body.ColumnDefinitions.Clear();
        Body.RowDefinitions.Clear();
        if (_inWindow)
        {
            Body.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Resource("SettingsNavWidth", 220.0))));
            Body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            Body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            Place(NavPane, row: 0, column: 0);
            Place(NavDivider, row: 0, column: 1);
            Place(ContentPane, row: 0, column: 2);
            NavPane.Padding = Resource("SettingsNavPadding", default(Thickness));
            QueryBox.Margin = Resource("SettingsQueryMargin", default(Thickness));
            NothingFound.Margin = QueryBox.Margin;
            ContentPane.Padding = Resource("SettingsContentPadding", default(Thickness));
            ContentPane.MinimumHeightRequest = -1;
            FooterButtons.Margin = Resource("SettingsFooterPadding", default(Thickness));
        }
        else
        {
            Body.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Body.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            Place(NavPane, row: 0, column: 0);
            Place(ContentPane, row: 1, column: 0);
            NavPane.Padding = default;
            QueryBox.Margin = default;
            NothingFound.Margin = Resource("SettingsHelpMargin", default(Thickness));
            ContentPane.Padding = Resource("SettingsCompactContentPadding", default(Thickness));
            ContentPane.MinimumHeightRequest = Resource("SettingsCompactMinHeight", -1.0);
            FooterButtons.Margin = Resource("SettingsCompactFooterPadding", default(Thickness));
        }
    }

    /// <summary>A size token from Styles.xaml (the app's merged resources).</summary>
    private static T Resource<T>(string key, T fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var value) == true && value is T typed ? typed : fallback;

    private static void Place(View view, int row, int column)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
    }
}
